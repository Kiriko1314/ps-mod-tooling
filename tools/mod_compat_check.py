# -*- coding: utf-8 -*-
"""mod 兼容性体检：
1) 提取每个 mod DLL 的 Harmony patch 目标（类型全名+方法名，来自 IL ldstr）
2) 在当前 Assembly-CSharp.dll 里验证目标存在
3) 标出多 mod 重叠 patch 的方法（崩溃高发区）
"""
import dnfile, re, sys, json, os, glob

GAME = os.path.join(os.environ["PS_GAME_DIR"], "Probably Stolen_Data", "Managed", "Assembly-CSharp.dll")

def type_index():
    pe = dnfile.dnPE(GAME)
    rows = pe.net.mdtables.TypeDef.rows
    idx = {}
    for td in rows:
        ns = td.TypeNamespace.value or ''
        name = td.TypeName.value or ''
        full = (ns + '.' + name) if ns else name
        idx.setdefault(full, []).append(td)
        idx.setdefault(name, []).append(td)
    return idx, pe

def methods_of(pe, td):
    md = pe.net.mdtables
    def rv(x):
        while isinstance(x, list) and x: x = x[0]
        while hasattr(x, 'value'): x = x.value
        return x if isinstance(x, int) else 1
    start = rv(td.MethodList) - 1
    rows = md.MethodDef.rows
    nxt = len(rows)
    for t2 in md.TypeDef.rows:
        s2 = rv(t2.MethodList) - 1
        if s2 > start and s2 < nxt: nxt = s2
    return {rows[i].Name.value for i in range(start, nxt) if rows[i].Name}

def patch_targets(mod_path):
    """Harmony 的 HarmonyMethod 参数在 attribute 构造函数里是 newobj+ldtoken+ldstr；
    简化启发式：整个 DLL 字符串堆里出现过的候选 (Type, 'method') 组合难精确还原，
    改用 ilspycmd 反编译产物里 grep [HarmonyPatch(...)] 更可靠。这里直接调 ilspycmd。"""
    pass

if __name__ == "__main__":
    import subprocess
    mods = sys.argv[1:]
    idx, pe = type_index()
    results = {}
    for mpath in mods:
        outdir = os.path.join(os.environ.get("PS_SCAN_OUT", os.getcwd()), "cchk_" + os.path.basename(mpath).replace(".dll", ""))
        import shutil; shutil.rmtree(outdir, ignore_errors=True)
        subprocess.run(["ilspycmd", mpath, "-o", outdir, "-p"], capture_output=True)
        hits = []
        for fp in glob.glob(outdir + "/**/*.cs", recursive=True):
            src = open(fp, encoding="utf-8", errors="ignore").read()
            for mm in re.finditer(r'\[HarmonyPatch\(([^]]*)\]\s*(?:(?:private|public|internal|static|\s)*class\s+\w+)?', src):
                arg = mm.group(1)
                tm = re.search(r'typeof\(([\w.]+)\)', arg)
                nm = re.search(r'"(\w+)"', arg.replace(tm.group(0), '') if tm else arg)
                if tm:
                    tname = tm.group(1).split('.')[-1]
                    ok_type = tname in idx
                    ok_meth = None
                    if ok_type and nm:
                        ok_meth = any(nm.group(1) in methods_of(pe, td) for td in idx[tname])
                    hits.append((tname, nm.group(1) if nm else "*", ok_type, ok_meth))
        results[os.path.basename(mpath)] = hits
    overlap = {}
    for dll, hits in results.items():
        for t, n, ot, om in hits:
            overlap.setdefault((t, n), []).append((dll, ot, om))
    out = open("compat_report.txt", "w", encoding="utf-8")
    bad = dup = 0
    for dll, hits in results.items():
        out.write(f"### {dll}: {len(hits)} 个 patch 目标\n")
        for t, n, ot, om in hits:
            flag = "OK " if (ot and (om or om is None)) else "MISSING!"
            if flag != "OK ": bad += 1
            out.write(f"  [{flag}] {t}.{n}\n")
    out.write("\n### 多 mod 重叠目标（潜在互踩点）\n")
    for (t, n), lst in overlap.items():
        if len({d for d, _, _ in lst}) > 1:
            dup += 1
            out.write(f"  {t}.{n} <= {sorted({d for d, _, _ in lst})}\n")
    out.write(f"\n合计缺失目标 {bad}，重叠 {dup}。缺失=游戏更新后必崩点；重叠=重点实测项。\n")
    out.close()
    print("report written, missing:", bad, "overlap:", dup)
