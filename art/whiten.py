#!/usr/bin/env python3
"""Makes every pixel of the exported icons white and keeps only the alpha channel. No dependencies."""
import pathlib, struct, sys, zlib
def lies(p):
    d = p.read_bytes(); i = 8; roh = b''
    while i < len(d):
        n, t = struct.unpack('>I4s', d[i:i+8]); c = d[i+8:i+8+n]; i += n + 12
        if t == b'IHDR': w, h, tiefe, art = struct.unpack('>IIBB', c[:10]); assert (tiefe, art) == (8, 6), f'{p}: need 8 bit RGBA'
        if t == b'IDAT': roh += c
    roh = zlib.decompress(roh); s = w * 4; alt = bytearray(s); z = []
    for y in range(h):
        f = roh[y*(s+1)]; r = bytearray(roh[y*(s+1)+1:(y+1)*(s+1)])
        for x in range(s):
            a = r[x-4] if x > 3 else 0; b = alt[x]; c = alt[x-4] if x > 3 else 0
            if f == 1: r[x] = (r[x] + a) & 255
            elif f == 2: r[x] = (r[x] + b) & 255
            elif f == 3: r[x] = (r[x] + (a + b) // 2) & 255
            elif f == 4:
                q = a + b - c; k = min((abs(q-a), 0, a), (abs(q-b), 1, b), (abs(q-c), 2, c))[2]; r[x] = (r[x] + k) & 255
        z.append(r); alt = r
    return w, h, z
for n in sys.argv[1:]:
    p = pathlib.Path(n); w, h, z = lies(p); aus = b''.join(b'\0' + b''.join(bytes((255, 255, 255, r[x+3])) for x in range(0, w*4, 4)) for r in z)
    k = lambda t, c: struct.pack('>I', len(c)) + t + c + struct.pack('>I', zlib.crc32(t + c)); p.write_bytes(b'\x89PNG\r\n\x1a\n' + k(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + k(b'IDAT', zlib.compress(aus, 9)) + k(b'IEND', b''))
