# -*- coding: utf-8 -*-
"""残余差异审计 v2：hunk 级配对归一化。
归一化后 < 行序列 == > 行序列 的 hunk 视为机械清理，自动抵消；
否则整 hunk 打印，供人审语义偏差。"""
import re, subprocess, os

QUAL = re.compile(r'\b(RenderHandler|Selectable|Scrollbar|ScrollRect|ItemFeature|FontLoader|ChemicalFeedbackHelper|ButtonElement|StoreClient|PlayerStore|StartingPerk|ES3|UnityEngine|System|Navigation|TMP_Settings|LocalizationSettings)\.')
INTENT = [
    r'6666', r'\? 30 : \(-30\)', r'ReputationRaw\([^)]*, 0,', r'const int Penalty = 0',
    r'Random\.Range\(100, 151\)', r'\? 250', r'Experience \+= 15',
    r'experience < (170|100|50)', r'experience >= 15',
    r'num, 0, districtDefinition\.EntryInvestigation',
    r'LootProbabilityPool\(E\("be_', r'using Object = ', r'using Random = ',
    r'using ModLog = global::ModLog', r'global::ModLog log', r'global::FontLoader',
    # 原版常量（THEIR 侧保留旧值=预期方向）
    r'ModReputationRaw\("BE_FACTION_OUTER_RING", -\d+, true\)', r'const int Penalty = 2',
    r'ReduceCrime\(instance, 2000', r'20000\)', r'flag2 \? 20 : \(-20\)',
]

def norm(s):
    s = QUAL.sub('', s)
    # ((T)(ref x)).member -> x.member（含三层括号变体），迭代到稳定（必须在 ref→out 之前）
    for _ in range(4):
        s2 = re.sub(r'\((?:\([A-Za-z_][\w.]*\)\s*)?\(ref ([\w.]+)\)\)\.', r'\1.', s)
        if s2 == s:
            break
        s = s2
    s = re.sub(r'\bref ([a-zA-Z_])', r'out \1', s)
    # T.op_Implicit(expr) -> (expr)，迭代处理嵌套
    for _ in range(4):
        s2 = re.sub(r'[A-Za-z_][\w.]*\.op_Implicit\(', '(', s)
        if s2 == s:
            break
        s = s2
    # (bool)(object)X != null 与隐式布尔视为同族
    s = re.sub(r'\(bool\)\(object\)([\w.]+)\s*!=\s*null', r'BOOLIMPLICIT(\1)', s)
    s = re.sub(r'BOOLIMPLICIT\(([\w.]+)\)', r'BOOLIMPLICIT(\1)', s)
    s = re.sub(r'^\(?BOOLIMPLICIT', 'BOOLIMPLICIT', s.strip())
    s = re.sub(r'\s+', ' ', s).strip()
    return s

def premerge(lines):
    """把 X = default(T); + ((T)(ref X))._002Ector(args); 两行合并成 X = new T(args);"""
    out = []
    i = 0
    while i < len(lines):
        m = re.match(r'^(\s*)([\w.]+) = default\(([A-Za-z_][\w.]*)\);\s*$', lines[i])
        if m and i + 1 < len(lines):
            m2 = re.match(r'^\s*\(\([A-Za-z_][\w.]*\)\(ref %s\)\)\._002Ector\((.*)\);\s*$' % re.escape(m.group(2)), lines[i + 1])
            if m2:
                out.append("%s%s = new %s(%s);" % (m.group(1), m.group(2), m.group(3), m2.group(1)))
                i += 2
                continue
        out.append(lines[i])
        i += 1
    return out

def intent(line):
    return any(re.search(p, line) for p in INTENT)

import sys
PAIRS = [(sys.argv[1], sys.argv[2])] if len(sys.argv) > 2 else [
    ("mods/tobacco/TobaccoExpansion", "audit/ws_tob/TobaccoExpansion"),
    ("mods/brewing/BrewingExpansion.Formal", "audit/ws_brew/BrewingExpansion.Formal"),
    ("mods/upperdistrict/UpperDistrict.Native", "audit/ws_upper/UpperDistrict.Native"),
    ("mods/upperdistrict/UpperDistrict.Native.Core", "audit/ws_upper/UpperDistrict.Native.Core"),
]

total_hunks = 0
for ours, theirs in PAIRS:
    for root, _, files in os.walk(ours):
        for f in sorted(files):
            if not f.endswith(".cs"):
                continue
            a = os.path.join(root, f)
            b = os.path.join(theirs, os.path.relpath(a, ours))
            if not os.path.exists(b):
                continue
            r = subprocess.run(["diff", "--strip-trailing-cr", a, b], capture_output=True)
            if r.returncode == 0:
                continue
            out = r.stdout.decode("utf-8", errors="replace")
            less, greater = [], []
            for line in out.splitlines():
                if line[:1] == "<":
                    less.append(line[2:])
                elif line[:1] == ">":
                    greater.append(line[2:])
            less, greater = premerge(less), premerge(greater)
            from collections import Counter
            cl = Counter(norm(l) for l in less)
            cg = Counter(norm(g) for g in greater)
            only_ours = cl - cg
            only_theirs = cg - cl
            if not only_ours and not only_theirs:
                continue
            print("==== %s" % os.path.relpath(a, "mods"))
            for l in less:
                if only_ours.get(norm(l)) and not intent(l):
                    only_ours[norm(l)] -= 1
                    print("  OURS  " + l)
            for g in greater:
                if only_theirs.get(norm(g)) and not intent(g):
                    only_theirs[norm(g)] -= 1
                    print("  THEIR " + g)
            total_hunks += 1
print("TOTAL SUSPECT FILES:", total_hunks)
