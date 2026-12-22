#!/usr/bin/env python3
"""Pictures of things the good graphics levels calculate for every pixel, so the cheap ones only have to look them up.
Lite.png    4x5 layers of 256: rgb = colour multiplier (.5 = neutral), a = how much a lamp shows. 0-15 as in Color.jpg, 10 = curtain wall, 16 = rooms in houses, 17 = shops.
Leaves.png  8 sprays of leaves, r = inside a leaf above .5, g = which leaf.   Clouds.png  tileable cloud noise."""
import numpy as np, os
from PIL import Image
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'game', 'Assets', 'Art'); frac = lambda x: x-np.floor(x)
def save(a, n): Image.fromarray((np.clip(a, 0, 1)*255+.5).astype('uint8')[::-1] if n != 'Lite.png' else (np.clip(a, 0, 1)*255+.5).astype('uint8')).save(os.path.join(ART, n))
def h21(x, y): p = [frac(x*.1031), frac(y*.1030), frac(np.full_like(x, 7.13)*.0973)]; d = p[0]*(p[1]+33.33)+p[1]*(p[2]+33.33)+p[2]*(p[0]+33.33); p = [q+d for q in p]; return frac((p[0]+p[1])*p[2])
def cs(*c): return np.array(c, float)
def lerp(a, b, t): return a+(b-a)*t
def rainbow(t): return .5+.5*np.cos(6.28*(t[..., None]+cs(0, .33, .67)))

# ---- rooms: the same little boxes as Interior() in TowCommon.hlsl, seen from four metres in front of the glass
def room(r, shop, S):
    sz = (3.0, 2.6) if shop else (1.25, 1.5); K = 3; n = S*K; v, u = np.mgrid[0:n, 0:n]; u = (u+.5)/n*sz[0]; v = (1-(v+.5)/n)*sz[1]; D = 5.5 if shop else 3.4
    d = np.stack([u-sz[0]/2, v-sz[1]*.55, np.full_like(u, 4.2)], -1); d /= np.linalg.norm(d, axis=-1, keepdims=True); mn = cs(-1.5 if shop else -.9, -.45 if shop else -.8, 0); mx = cs(sz[0]+(1.5 if shop else .9), sz[1]+(.35 if shop else .5), D); p = np.stack([u, v, 0*u], -1)
    inv = 1/np.where(np.abs(d) < 1e-4, 1e-3, d); tt = np.maximum((mn-p)*inv, (mx-p)*inv); t = tt.min(-1); q = p+d*t[..., None]; r1, r2, r3, r4 = frac(r*7.31), frac(r*13.7), frac(r*31.1), frac(r*57.3)
    wall = cs(.62, .55, .42) if r1 < .25 else cs(.42, .52, .52) if r1 < .5 else cs(.60, .42, .34) if r1 < .75 else cs(.66, .64, .58); c = np.zeros(u.shape+(3,))+wall*(.9 if shop else 1); X = lambda m: m[..., None]; up = d[..., 1] > 0; fl = t == tt[..., 1]; back = t == tt[..., 2]
    if shop:
        x = np.where(back, q[..., 0], q[..., 2]); y = q[..., 1]-mn[1]; kind = frac(r*83.7); w = ~fl
        if kind < .42:
            gx, gy = x/.17, y/.41; ix, iy = np.floor(gx), np.floor(gy); fx, fy = gx-ix, gy-iy; hh = h21(ix+r*77, iy+r*77); pc = lerp(rainbow(hh*3.1), .42, .62)*.62; g = np.where(X((fy < .78*frac(hh*9)+.12) & (fx > .06)), pc, cs(.10, .08, .06)); g = np.where(X(fy > .93), cs(.36, .29, .21), g); g = np.where(X(np.mod(ix+400, 11) < 1), cs(.26, .20, .15), g); c = np.where(X(w & (y < 2.05)), g, c)
        elif kind < .68:
            k = np.floor(x/.11); hh = h21(k, np.full_like(k, np.floor(r*99))); pc = lerp(rainbow(hh*2.3+r2), .38, .55)*X(.45+.35*frac(x/.11)); pc = np.where(X(y > 1.6), .55, pc); pc = np.where(X(y < .8+.35*hh), wall*.5, pc); c = np.where(X(w & (y > .55) & (y < 1.65) & (np.abs(frac(x*.31+r2)-.5) < .40)), pc, c)
        low = w & (y < .95) & ((kind < .68) & (kind >= .42) | back) if kind >= .42 else w & False; c = np.where(X(low), np.where(X(np.abs(frac(x*.45+r3)-.5) < .33), np.where(X(y > .86), cs(.55, .42, .28), cs(.24, .16, .10)), wall*.55), c)
        c = np.where(X(back & (np.abs(frac(x*.5+r2)-.5) < .28) & (y > 2.2) & (y < 2.75)), rainbow(r2+np.floor(x*.5+r2)*.37), c); fc = lerp(.22, .42, np.mod(np.floor(q[..., 0]*1.6)+np.floor(q[..., 2]*1.6), 2)); lamp = (np.abs(frac(q[..., 0]*.42)-.5) < .12)*(np.abs(frac(q[..., 2]*.5)-.5) < .36)*1.2; c = np.where(X(fl), np.where(X(up), cs(.62, .62, .60)+X(lamp), X(fc)*np.ones(3)), c)
    else:
        fx, fy = np.abs(q[..., 0]-sz[0]*(.3+.4*r2)), np.abs(q[..., 1]-sz[1]*.62); pic = np.where(X((fx < .29) & (fy < .21)), .35+.35*np.cos(6.28*(r4+X(q[..., 1])*.8+cs(0, .33, .67))), cs(.12, .08, .05)); c = np.where(X(back & (fx < .34) & (fy < .26)), pic, c); c = np.where(X(back & (q[..., 1] < .15+.25*r4)), cs(.20, .12, .10)+.18*r2, c); c = np.where(X(fl), np.where(X(up), cs(.62, .62, .60), cs(.30, .19, .12)), c)
    c = c*X(1-.55*np.clip(q[..., 2]/D, 0, 1))
    if not shop:
        a = u/sz[0]; cw = r2*.30; fold = .78+.22*np.sin(u*46+r*50); cc = cs(.72, .68, .60) if r1 < .5 else cs(.45, .30, .28) if r1 < .7 else cs(.46, .52, .56); side = (a < cw) | (a > 1-cw); c = np.where(X(side), cc*X(fold)*1.9, c)
        if r4 < .4: c = np.where(X(~side & (v/sz[1] > .35+r3*.6)), cs(.70, .68, .62)*X(.70+.30*(frac(v*17) > .3))*1.9, c)
    c = np.clip(c, 0, 2).reshape(S, K, S, K, 3).mean((1, 3)); return c
def rooms(shop):
    W = np.ones((256, 256, 4)); B = 60
    for i in range(16):
        # each room has a two pixel rim of itself, so the small mips do not bleed much
        im = np.pad(room((i+.37)/16*.93+.031*(i % 3), shop, B), ((2, 2), (2, 2), (0, 0)), 'edge'); y, x = i//4*64, i % 4*64; W[192-y:256-y, x:x+64, :3] = im*.5
    return W

# ---- curtain wall: 8 x 8 panes. a = somebody is still at work
def tower():
    n = 512; Y, X = np.mgrid[0:n, 0:n]; cx, cy = X/n*8, (1-(Y+.5)/n)*8; ix, iy = np.floor(cx), np.floor(cy); fx, fy = cx-ix, cy-iy; R = np.random.default_rng(4).random((8, 8)); r = R[iy.astype(int), ix.astype(int)]
    pane = (fx > .07) & (fx < .93) & (fy > .12) & (fy < .95); blind = (fy >= 1-r*.55)*1.; m = .5*(.7+.6*r)*(1+blind*.75); m = np.where(pane, m, .66); lit = (r > .60)*(.85-blind*.45)*(.25+.75*frac(r*17))*np.where(fy > .35, 1, .55)*pane; W = np.stack([m, m, m, lit], -1); return W.reshape(256, 2, 256, 2, 4).mean((1, 3))

C = np.asarray(Image.open(os.path.join(ART, '..', 'Resources', 'Pbr', 'Color.jpg'))).astype(float)/255; D = np.asarray(Image.open(os.path.join(ART, '..', 'Resources', 'Pbr', 'Surface.jpg'))).astype(float)/255; L = []
def small(a): return a.reshape(256, 4, 256, 4, -1).mean((1, 3))
for i in range(16):
    q = np.s_[i//4*1024:i//4*1024+1024, i % 4*1024:i % 4*1024+1024]; g = small(C[q]**2*2); n = small(D[q])-.5
    if i == 1: g = g*0+.5
    if i == 12: g = .5*(g/.5)**.35
    g = .5+(g-.5)*1.0+n[..., 1:2]*{2: .30, 6: .35, 7: .35, 8: .15, 9: .35}.get(i, .12)+n[..., :1]*{8: .30}.get(i, 0); L.append(np.concatenate([g, g[..., :1]*0+1], -1))    # a little of the bumps, painted on
L[10] = tower(); L += [rooms(False), rooms(True), L[0], L[0]]; W = np.zeros((1280, 1024, 4))
for i, l in enumerate(L): W[i//4*256:i//4*256+256, i % 4*256:i % 4*256+256] = l
save(W, 'Lite.png')

# ---- leaves
S = 128; W = np.zeros((S*2, S*4, 3)); Y, X = np.mgrid[0:S, 0:S]; X = (X+.5)/S-.5; Y = (Y+.5)/S-.5
for k in range(8):
    best = np.full((S, S), -1.); idx = np.zeros((S, S))
    for i in range(11):
        a = i*2.39996+k*1.7; r = .37*np.sqrt((i+.35)/11); b = a+np.sin(i*5.1+k*3)*.9; qx, qy = X-r*np.cos(a), Y-r*np.sin(a); x = (qx*np.cos(b)+qy*np.sin(b))/.165; y = (-qx*np.sin(b)+qy*np.cos(b))/.082; v = 1-x*x-np.abs(y); idx = np.where(v > best, frac(i*.37+k*.21), idx); best = np.maximum(best, v)
    rim = np.minimum(np.minimum(X+.5, .5-X), np.minimum(Y+.5, .5-Y))*S < 1.6; best = np.where(rim, -1, best); W[k//4*S:k//4*S+S, k % 4*S:k % 4*S+S] = np.stack([.5+.5*best, idx, idx*0], -1)
save(W, 'Leaves.png')

# ---- clouds: five octaves of value noise that repeat every 16 units
N = 512; P = 16; Y, X = np.mgrid[0:N, 0:N]*P/N; s = np.zeros((N, N)); a = .5; R = np.random.default_rng(918)
for o in range(5):
    m = P*2**o; g = R.random((m, m)); x, y = X*2**o, Y*2**o; ix, iy = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x-ix, y-iy; fx, fy = fx*fx*(3-2*fx), fy*fy*(3-2*fy); G = lambda i, j: g[(iy+j) % m, (ix+i) % m]; s += a*lerp(lerp(G(0, 0), G(1, 0), fx), lerp(G(0, 1), G(1, 1), fx), fy); a *= .5
save(s, 'Clouds.png')
