def snow(b, P):
    h, w = b.shape[:2]; r = np.random.default_rng(4); im = Image.new('F', (w, h)); d = ImageDraw.Draw(im)
    for _ in range(900): z = r.random()**3*7*h/1296+1; x, y = r.random()*w, r.random()*h; d.ellipse((x-z, y-z*1.15, x+z, y+z*1.15), fill=float(.55+.45*r.random()))
    return lerp(b, np.array([.95, .97, 1.]), blur(np.asarray(im), 1)[..., None]).astype(np.float32)
def bolt(b, P):
    h, w = b.shape[:2]; r = np.random.default_rng(14); im = Image.new('F', (w, h)); d = ImageDraw.Draw(im)
    def go(x, y, ang, n, t):
        for i in range(n):
            q = ang+(r.random()-.5)*1.5; l = h*.035*(.6+r.random()); X, Y = x+np.sin(q)*l, y+np.cos(q)*l; d.line((x, y, X, Y), fill=1.0, width=max(1, int(t))); x, y, t = X, Y, t*.94
            if t > 3 and r.random() < .22: go(x, y, ang+(r.random()-.5)*2, n//3, t*.5)
    go(w*.80, 0, -.15, 20, 11*h/1296); m = np.asarray(im); return np.clip(b+blur(m, 26*h/1296)[..., None]*hexc('#8fa8ff')*1.6+blur(m, 1)[..., None], 0, 1).astype(np.float32)
ROAD = ('#6b3d63', '#1d1833', '#ffd27a')
LOOK = dict(
    joe=dict(sun=(.70, .60), far=(.55, 0), layers=['far', 'bg'], haze='#c9607a', ground=ROAD),
    darlene=dict(sky=('#0f0b33', '#2c1a5e', '#7a2b80', '#ff5fa0'), shade='#2a1a6b', lit='#ffe0ee', hot='#ffd0e8', rim='#ff4fa8', haze='#6a2f86', rays=.12, ray='#ff7ac0', disc=.09, disccol='#ffe6f2', sun=(.82, .22), cloud=('#3b1f6b', '#a2408f'), stars=1, far=(.62, 0), layers=['far', 'bg'], ground=('#4a2a66', '#120d2a', '#ff8ac6')),
    dub=dict(sky=('#0d4a55', '#1f7f78', '#8fbf6a', '#f2e27a'), shade='#123f57', lit='#fbffd8', hot='#fdffc0', rim='#c6ff5a', haze='#7fb27a', rays=.28, ray='#f6ffa8', disc=.11, disccol='#fdffd0', sun=(.70, .34), cloud=('#2c7f7a', '#c9e08a'), far=(.60, 0), layers=['far', 'bg'], ground=('#6d7a45', '#16302e', '#e9f29a')),
    tater=dict(sky=('#7a1420', '#c8321f', '#f2762a', '#ffd23d'), shade='#4a1030', lit='#fff0c8', hot='#fff2a8', rim='#ffd23d', haze='#ee8a3a', rays=.5, ray='#ffdf6a', disc=.12, disccol='#fff6c0', sun=(.60, .60), cloud=('#a02a24', '#ffa640'), far=(.62, 0), layers=['far', 'bg'], ground=('#a8482a', '#2c1020', '#ffe07a')),
    rhonda=dict(sky=('#0b1326', '#1d3558', '#3f6e93', '#a9cfe0'), shade='#101f45', lit='#eaf4ff', hot='#ffffff', rim='#6ab8ff', haze='#5d87a8', rays=0, disc=0, sun=(.7, .5), cloud=('#16233f', '#6f97b8'), far=(.60, 0), layers=['far', 'bg'], extra=bolt, ground=('#3c5a78', '#0c1428', '#ffc933')),
    chad=dict(sky=('#25157a', '#8a2aa8', '#ff4f9a', '#ffc27a'), shade='#35187a', lit='#fff0fb', hot='#ffffff', rim='#38d6ff', haze='#d65aa8', rays=.22, ray='#ffd0f0', disc=.17, disccol='#ffe89a', sun=(.66, .58), cloud=('#7a2aa0', '#ff86b8'), far=(.60, 0), layers=['far', 'bg'], ground=('#8a3a8f', '#1c0f3f', '#7ff0ff')),
    gary=dict(sky=('#2f6fa8', '#6fb0c8', '#d8dfae', '#ffd98a'), shade='#29406f', lit='#fff7dc', hot='#fffbe0', rim='#ffb14a', haze='#b9cdb0', rays=.30, ray='#fff0b0', disc=.10, disccol='#fffbe0', sun=(.80, .30), cloud=('#8fbfd0', '#fff2cf'), far=(.60, 0), layers=['far', 'bg'], ground=('#a58d6a', '#33304a', '#fff0b0')),
    goose=dict(sky=('#050509', '#3a0a12', '#a3161a', '#ff5a2a'), shade='#23081c', lit='#ffeadd', hot='#fff6ea', rim='#ff3b22', haze='#7a1a20', rays=.35, ray='#ff7a3a', disc=.20, disccol='#ffb84a', sun=(.60, .52), cloud=('#2a070d', '#c22a1e'), far=(.66, .0), layers=['far', 'bg'], ground=('#6a1a20', '#120610', '#ffb060')),
    xmas=dict(sky=('#0a1440', '#21357a', '#5a6fb8', '#ffc0a8'), shade='#1b2a66', lit='#f2f6ff', hot='#ffffff', rim='#ffcf6a', haze='#7486c4', rays=.10, ray='#cfe0ff', disc=.07, disccol='#fffbe8', sun=(.74, .24), cloud=('#1c2c6a', '#8c9fe0'), stars=1, far=(.60, 0), layers=['far', 'bg'], extra=snow, lanes=(), ground=('#b8c6ee', '#eef3ff', '#ffffff')),
)
