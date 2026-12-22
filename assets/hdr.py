"""Radiance .hdr pictures with nothing but numpy."""
import numpy as np
def read(p):
    b = open(p, 'rb').read(); i = b.index(b'\n\n')+2; j = b.index(b'\n', i); t = b[i:j].split(); h, w = int(t[1]), int(t[3]); d = np.frombuffer(b, np.uint8, offset=j+1).tolist() if False else memoryview(b)[j+1:]; o = np.empty((h, 4, w), np.uint8); k = 0
    for y in range(h):
        assert d[k] == 2 and d[k+1] == 2; k += 4
        for c in range(4):
            x = 0; row = o[y, c]
            while x < w:
                n = d[k]; k += 1
                if n > 128: n -= 128; row[x:x+n] = d[k]; k += 1
                else: row[x:x+n] = np.frombuffer(d[k:k+n], np.uint8); k += n
                x += n
    e = o[:, 3].astype(np.int32)-136; return o[:, :3].transpose(0, 2, 1).astype(np.float32)*np.where(o[:, 3] > 0, np.exp2(e.astype(np.float32)), 0)[..., None]
def write(p, a):
    h, w, _ = a.shape; m = np.maximum(a.max(2), 1e-9); f, e = np.frexp(m); s = (f*256/m)[..., None]; q = np.empty((h, w, 4), np.uint8); q[..., :3] = np.clip(a*s, 0, 255); q[..., 3] = np.clip(e+128, 0, 255); q[m < 1e-8] = 0
    with open(p, 'wb') as o:
        o.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n' % (h, w))
        for y in range(h):
            o.write(bytes([2, 2, w >> 8, w & 255]))
            for c in range(4):
                r = q[y, :, c]
                for x in range(0, w, 128): t = r[x:x+128].tobytes(); o.write(bytes([len(t)])+t)
