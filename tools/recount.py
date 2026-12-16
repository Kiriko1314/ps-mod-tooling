#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""仓库自带复算器：只读本仓库内容，重算 manifest/repo-metrics.json 的每个数字并比对。

这是 README「怎么复算」一列的真身——不需要工地、不需要游戏、不需要任何第三方 mod。

用法： python tools/recount.py
退出码 0 = 全部一致；非 0 = 有偏差（逐条打印）。
"""
import json
import os
import re
import sys

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def read(p):
    return open(p, encoding="utf-8", errors="replace").read()


def cs_files(base):
    out = []
    for dp, _dn, fn in os.walk(base):
        out += [os.path.join(dp, f) for f in fn if f.endswith(".cs")]
    return out


def split_top(s):
    out, depth, cur = [], 0, ""
    for ch in s:
        if ch in "([{":
            depth += 1
        elif ch in ")]}":
            depth -= 1
        if ch == "," and depth == 0:
            out.append(cur)
            cur = ""
        else:
            cur += ch
    if cur.strip():
        out.append(cur)
    return out


def parse_patch_args(argstr):
    """typeof(X),"m" / "Ns.Type","m" / typeof(X),nameof(X.M) 三种写法都认。"""
    ty = me = None
    for a in split_top(argstr):
        a = a.strip()
        if a.startswith("typeof(") and a.endswith(")"):
            ty = a[7:-1].strip()
        elif a.startswith("nameof(") and a.endswith(")"):
            me = a[7:-1].strip().rsplit(".", 1)[-1]
        elif a.startswith('"'):
            v = a.strip('"')
            if ty is None and "." in v:
                ty = v
            elif me is None:
                me = v
    return ty, me


def patch_attrs(text):
    out = []
    for m in re.finditer(r"\[HarmonyPatch\(", text):
        i = m.end() - 1
        depth = 0
        for j in range(i, len(text)):
            if text[j] == "(":
                depth += 1
            elif text[j] == ")":
                depth -= 1
                if depth == 0:
                    out.append(text[i + 1:j])
                    break
    return out


def main():
    mods_dir = os.path.join(ROOT, "mods")
    tools_dir = os.path.join(ROOT, "tools")
    cs = cs_files(mods_dir)
    cs_lines = sum(len(read(p).splitlines()) for p in cs)
    points, targets = 0, set()
    for p in cs:
        for arg in patch_attrs(read(p)):
            points += 1
            ty, me = parse_patch_args(arg)
            if ty and me:
                targets.add((ty, me))
    patch_types = len({t for t, _m in targets})

    tool_scripts = [f for f in os.listdir(tools_dir)]
    tool_lines = sum(len(read(os.path.join(tools_dir, f)).splitlines()) for f in tool_scripts)

    tw = json.loads(read(os.path.join(ROOT, "manifest", "tweaks.json")))["entries"]
    corpus = "".join(read(p) for p in cs)
    ok = bad = rec = 0
    for t in tw:
        if t.get("verify") == "record":
            rec += 1
            continue
        impl_hit = bool(t.get("impl")) and t["impl"] in corpus
        to = t["to"]
        vals = [to] if isinstance(to, int) else (to if isinstance(to, list) else [])
        val_hit = all(str(abs(v)) in corpus for v in vals)
        if impl_hit and val_hit:
            ok += 1
        else:
            bad += 1
            print("  ! %s 对不上：impl=%s 数值=%s" % (t["id"], impl_hit, val_hit))

    td = read(os.path.join(mods_dir, "zhb_tweaks", "src", "TweakData.cs"))
    block = td[td.index("WineWeights"):]
    wine_n = len(re.findall(r'\["be_[^"]+"\]\s*=', block))
    wine_sum = sum(int(v) for v in re.findall(r"=\s*(\d+),", block))

    files_total = sum(len(fs) for _d, _dn, fs in os.walk(ROOT)
                      if ".git" not in os.path.relpath(_d, ROOT).split(os.sep))
    # 口径对齐：声明值在 repo-metrics.json 写盘之前统计，故此处排除该文件自身
    if os.path.isfile(os.path.join(ROOT, "manifest", "repo-metrics.json")):
        files_total -= 1

    got = {
        "mods_self_authored": len([d for d in os.listdir(mods_dir) if os.path.isdir(os.path.join(mods_dir, d))]),
        "self_authored_cs_files": len(cs),
        "self_authored_cs_lines": cs_lines,
        "harmony_patch_points": points,
        "harmony_patch_targets": len(targets),
        "harmony_patch_types": patch_types,
        "tool_scripts": len(tool_scripts),
        "tool_script_lines": tool_lines,
        "tweak_entries": len(tw),
        "tweak_replay_consistent": ok,
        "tweak_replay_mismatch": bad,
        "tweak_record_only": rec,
        "wine_pool_entries": wine_n,
        "wine_weight_total": wine_sum,
        "files_total": files_total,
    }
    declared = json.loads(read(os.path.join(ROOT, "manifest", "repo-metrics.json")))

    print("== 复算 vs 声明 ==")
    diff = 0
    for k, v in got.items():
        d = declared.get(k)
        flag = "OK" if d == v else "DIFF"
        if d != v:
            diff += 1
        print("  %-28s 复算=%-8s 声明=%-8s %s" % (k, v, d, flag))
    print("\n=== 复算偏差 %d 项：%s ===" % (diff, "PASS" if diff == 0 and bad == 0 else "FAIL"))
    return 0 if diff == 0 and bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
