# -*- coding: utf-8 -*-
"""用模块导出表(EAT)给崩溃栈上的模块偏移做符号化；并对比多个 dump 的崩溃地址。"""
import struct, sys, os

def parse_pe(dirpath_or_file):
    d = open(dirpath_or_file, 'rb').read()
    return d

def eat_symbols(dll_path):
    d = open(dll_path, 'rb').read()
    pe_off = struct.unpack_from('<I', d, 0x3C)[0]
    num_sec = struct.unpack_from('<H', d, pe_off + 6)[0]
    opt_size = struct.unpack_from('<H', d, pe_off + 20)[0]
    opt_off = pe_off + 24
    magic = struct.unpack_from('<H', d, opt_off)[0]
    if magic == 0x20B:
        exp_rva, exp_size = struct.unpack_from('<II', d, opt_off + 112)
    else:
        exp_rva, exp_size = struct.unpack_from('<II', d, opt_off + 96)
    sec_off = opt_off + opt_size
    secs = []
    for i in range(num_sec):
        o = sec_off + i * 40
        name = d[o:o + 8].rstrip(b'\0').decode()
        vsize, vaddr, rawsize, rawptr = struct.unpack_from('<IIII', d, o + 8)
        secs.append((vaddr, vsize, rawptr, rawsize))
    def rva2off(rva):
        for va, vs, rp, rs in secs:
            if va <= rva < va + max(vs, rs):
                return rp + (rva - va)
        return None
    if exp_rva == 0:
        return []
    eo = rva2off(exp_rva)
    nnames, = struct.unpack_from('<I', d, eo + 24)
    names_rva, = struct.unpack_from('<I', d, eo + 32)
    ords_rva, = struct.unpack_from('<I', d, eo + 36)
    funcs_rva, = struct.unpack_from('<I', d, eo + 28)
    no = rva2off(names_rva)
    oo = rva2off(ords_rva)
    fo = rva2off(funcs_rva)
    out = []
    for i in range(nnames):
        nrva, = struct.unpack_from('<I', d, no + i * 4)
        off = rva2off(nrva)
        name = d[off:d.index(b'\0', off)].decode('ascii', 'replace')
        ordi, = struct.unpack_from('<H', d, oo + i * 2)
        frva, = struct.unpack_from('<I', d, fo + ordi * 4)
        out.append((frva, name))
    out.sort()
    return out

def symbolize(syms, offset):
    best = None
    for rva, name in syms:
        if rva <= offset:
            best = (rva, name)
        else:
            break
    return best

if __name__ == '__main__':
    mono = os.path.join(os.environ["PS_GAME_DIR"], "MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll")
    syms = eat_symbols(mono)
    print('exports:', len(syms))
    for off in (0x751d80, 0x751db8, 0x4a612):
        if off == 0x4a612:
            continue
        b = symbolize(syms, off)
        print(hex(off), '->', b[1] if b else None, '+' + hex(off - b[0]) if b else '')
