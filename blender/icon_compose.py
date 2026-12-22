"""Hazard stripes + Joe = the app icon."""
import os, math
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); S = 1024
def make(pad=0, k=2):
    n = S*k; im = Image.new('RGB', (n, n), '#ffc933'); d = ImageDraw.Draw(im); w = n//7
    for i in range(-8, 16): x = i*w*2; d.polygon([(x, n), (x+w, n), (x+w+n, 0), (x+n, 0)], fill='#14181f')
    c = n/2; r = n*(.425-pad); d.ellipse([c-r, c-r, c+r, c+r], fill='#fff6e0'); r *= .935; d.ellipse([c-r, c-r, c+r, c+r], fill='#c8261d')
    f = Image.open(f'{R}/assets/joe-face.png').convert('RGBA'); z = int(r*2.12); f = f.resize((z, z), Image.LANCZOS); x, y = int(c-z/2), int(c-z*.5+r*.06)
    lay = Image.new('RGBA', (n, n)); lay.paste(f, (x, y)); m = Image.new('L', (n, n)); md = ImageDraw.Draw(m); md.rectangle([0, 0, n, int(c)], fill=255); md.ellipse([c-r, c-r, c+r, c+r], fill=255)
    a = Image.composite(lay.getchannel('A'), Image.new('L', (n, n)), m); sh = a.filter(ImageFilter.GaussianBlur(n/70)).point(lambda v: v*.5); im.paste((20, 8, 6), (0, int(n*.012)), sh); im.paste(lay.convert('RGB'), (0, 0), a)
    return im.resize((S, S), Image.LANCZOS)
i = make(); i.save(f'{R}/game/Assets/Art/Icon.png'); i.resize((512, 512), Image.LANCZOS).save(f'{R}/game/Assets/WebGLTemplates/Joe/icon.png'); make(.09).save(f'{R}/game/Assets/Art/IconRound.png'); i.resize((512, 512), Image.LANCZOS).save(f'{R}/assets/icon.png')
