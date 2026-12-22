#!/usr/bin/env python3
"""16 tileable detail layers packed 4x4. R,G = normal xy, B = albedo multiplier (.5 = neutral), A = smoothness offset (.5 = neutral)."""
import numpy as np, os
from PIL import Image
N = 512; rng = np.random.default_rng(66); Y, X = np.mgrid[0:N, 0:N]/N
def fbm(beta=2., lo=1, hi=256, seed=0):
    r = np.random.default_rng(seed); f = np.fft.fftfreq(N)*N; k = np.hypot(*np.meshgrid(f, f)); a = np.where((k >= lo) & (k <= hi), 1/np.maximum(k, 1)**(beta/2+.5), 0); z = np.fft.ifft2(np.fft.fft2(r.normal(size=(N, N)))*a).real; return (z-z.min())/(z.max()-z.min())
def sm(x, a, b): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def pack(h, alb, smo, s=2.):
    gx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*N/64*s; gy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*N/64*s; l = np.sqrt(gx**2+gy**2+1); return np.stack([.5-.5*gx/l, .5+.5*gy/l, np.clip(alb, 0, 1), np.clip(smo, 0, 1)], -1)
F = np.full((N, N), .5); fine, mid, big = fbm(.6, 40, 256, 1), fbm(1.6, 4, 256, 2), fbm(2.4, 1, 64, 3)
def bricks(rows, cols, g, seed, var):
    r = np.floor(Y*rows); xo = (X*cols+.5*(r % 2)) % cols; c = np.floor(xo); fx, fy = xo-c, Y*rows-r; m = sm(np.minimum(fx, 1-fx)*cols/ cols*1., g*rows/cols*.5, g*rows/cols*.5+.05)*sm(np.minimum(fy, 1-fy), g, g+.08); v = np.random.default_rng(seed).uniform(-var, var, (rows, cols+1)); return m, v[r.astype(int), c.astype(int)]
L = []
L.append(pack(F, F+(mid-.5)*.05, F, 1)); L.append(pack(fine*.02, F, F, 1))
m, v = bricks(16, 6, .07, 1, .16); L.append(pack(m*.10+fine*.03, .5*m+(1-m)*.72+v*m+(mid-.5)*.12, F-.05*(1-m)))
cr = sm(np.abs(fbm(2.2, 2, 80, 9)-.5), 0, .012); L.append(pack(fine*.03+cr*.03, F+(mid-.5)*.22+(big-.5)*.18-(1-cr)*.18, F))
sp = (rng.random((N, N)) > .9)*1.; cr = sm(np.abs(fbm(2.1, 2, 90, 12)-.5), 0, .010); L.append(pack(fine*.10+cr*.05, F+(fine-.5)*.5+sp*.12+(big-.5)*.25-(1-cr)*.22, F+(big-.5)*.3))
bl = fbm(.9, 20, 256, 14); L.append(pack(bl*.25, F+(bl-.5)*.75+(big-.5)*.35, F))
q = (Y*8) % 1; L.append(pack(q*.12+fine*.01, F-.28*sm(q, .90, .98)+(mid-.5)*.08, F, 1.5))
r = np.floor(Y*10); xo = X*8+.5*(r % 2); fx, fy = xo % 1, (Y*10) % 1; vv = np.random.default_rng(5).uniform(-.16, .16, (10, 9)); L.append(pack(fy*.10+sm(np.minimum(fx, 1-fx), 0, .05)*.05+fine*.05, F+vv[r.astype(int), np.floor(xo).astype(int) % 8]-.2*sm(fy, .9, .98)+(fine-.5)*.3, F))
rb = np.abs(((X*10) % 1)-.5)*2; L.append(pack(sm(rb, .3, .7)*.10, F-.12*(1-sm(rb, .2, .5))+(big-.5)*.12, F+(big-.5)*.2))
m, v = bricks(6, 3, .03, 8, .10); L.append(pack(m*.10+mid*.06, .5*m+(1-m)*.32+v*m+(mid-.5)*.2, F)); L.append(pack(F, F, F, 0))
lf = fbm(.7, 14, 200, 21); L.append(pack(lf*.35, F+(lf-.5)*.85+(big-.5)*.2, F))
ru = sm(fbm(2., 2, 200, 31), .52, .66); L.append(pack(ru*.05+fine*.03, F-ru*.24+(mid-.5)*.2, F-ru*.45)); d = fbm(1.5, 3, 256, 41); L.append(pack(d*.25+fine*.05, F+(d-.5)*.5, F+(big-.5)*.4))
wv = np.sin(X*2*np.pi*64)*np.sin(Y*2*np.pi*64); L.append(pack(wv*.02+.02*mid, F+wv*.06+(mid-.5)*.10, F, 1)); bk = fbm(1.3, 4, 256, 51); bk = (bk+np.roll(bk, 40, 0)+np.roll(bk, 90, 0))/3; g = np.sin(X*2*np.pi*12+(bk-.5)*18); L.append(pack(g*.05+bk*.1, F+g*.14+(bk-.5)*.4, F))
W = np.zeros((N*4, N*4, 4))
for i, l in enumerate(L): W[(i//4)*N:(i//4+1)*N, (i % 4)*N:(i % 4+1)*N] = l
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'builds', 'pbr'); os.makedirs(O, exist_ok=True); Image.fromarray((W*255).astype('uint8'), 'RGBA').save(os.path.join(O, 'detail.png'))   # make_pbr.py takes the patterns nobody can scan from here
