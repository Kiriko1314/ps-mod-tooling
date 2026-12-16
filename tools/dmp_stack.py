# -*- coding: utf-8 -*-
"""minidump 崩溃线程栈扫描：把栈上落在已加载模块范围内的返回地址按栈序打印。"""
import struct, sys

p = sys.argv[1] if len(sys.argv) > 1 else sys.exit("usage: dmp_stack.py <path to .dmp>")
full = open(p, 'rb').read()
sig, ver, streams, dir_rva = struct.unpack_from('<IIII', full, 0)
mods = []
exc_tid = None
threads = []
for i in range(streams):
    st, ln, rva = struct.unpack_from('<III', full, dir_rva + i * 12)
    if st == 6:
        exc_tid, = struct.unpack_from('<I', full, rva)
    elif st == 4:
        n = struct.unpack_from('<I', full, rva)[0]
        off = rva + 4
        for j in range(n):
            base, size = struct.unpack_from('<QI', full, off)
            nm_rva = struct.unpack_from('<I', full, off + 20)[0]
            ln2 = struct.unpack_from('<I', full, nm_rva)[0]
            name = full[nm_rva + 4:nm_rva + 4 + ln2].decode('utf-16-le', errors='replace')
            mods.append((base, base + size, name.rsplit('\\', 1)[-1]))
            off += 108
    elif st == 3:
        n = struct.unpack_from('<I', full, rva)[0]
        off = rva + 4
        for j in range(n):
            tid, = struct.unpack_from('<I', full, off)
            sbase, ssize = struct.unpack_from('<QQ', full, off + 8)
            dsz, drva = struct.unpack_from('<II', full, off + 24)
            threads.append((tid, sbase, dsz, drva))
            off += 48


def modof(a):
    for b, e, n in mods:
        if b <= a < e:
            return n + '+' + hex(a - b)
    return None


for tid, sbase, dsz, drva in threads:
    if tid != exc_tid:
        continue
    stk = full[drva:drva + dsz]
    print('thread', tid, 'stack', hex(sbase), 'bytes', len(stk))
    hits = []
    for o in range(0, len(stk) - 7, 8):
        v, = struct.unpack_from('<Q', stk, o)
        m = modof(v)
        if m and (not hits or hits[-1][1] != m):
            hits.append((o, m))
    for o, m in hits[:90]:
        print('  %04X %s' % (o, m))
    break
