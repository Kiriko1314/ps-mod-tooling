# -*- coding: utf-8 -*-
import struct, glob, os

def info(p):
    full = open(p, 'rb').read()
    sig, ver, streams, dir_rva = struct.unpack_from('<IIII', full, 0)
    mods = []
    exc = None
    for i in range(streams):
        st, ln, rva = struct.unpack_from('<III', full, dir_rva + i * 12)
        if st == 6:
            code, flags = struct.unpack_from('<II', full, rva + 8)
            addr, = struct.unpack_from('<Q', full, rva + 24)
            exc = (code, addr)
        elif st == 4:
            n = struct.unpack_from('<I', full, rva)[0]
            off = rva + 4
            for j in range(n):
                base, size = struct.unpack_from('<QI', full, off)
                nm = struct.unpack_from('<I', full, off + 20)[0]
                l = struct.unpack_from('<I', full, nm)[0]
                name = full[nm + 4:nm + 4 + l].decode('utf-16-le', 'replace')
                mods.append((base, base + size, name.rsplit(chr(92), 1)[-1]))
                off += 108
    code, addr = exc
    hit = None
    for b, e, n in mods:
        if b <= addr < e:
            hit = n + '+' + hex(addr - b)
    return code, hit

CRASH_DIR = os.environ.get("PS_CRASHDUMPS") or os.path.join(os.environ.get("LOCALAPPDATA", ""), "CrashDumps")
for p in sorted(glob.glob(os.path.join(CRASH_DIR, '*.dmp')), key=os.path.getmtime):
    c, h = info(p)
    print(os.path.basename(p), 'code=%08X' % c, 'at', h)
