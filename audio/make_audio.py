#!/usr/bin/env python3
"""Every sound in Joe's Towing is synthesised here with numpy. No samples, no licences, no lawyers (sorry, Brad).
usage: make_audio.py [group ...]    groups: sfx voice music1 music2 music3 music4 music5 music6"""
import numpy as np, os, sys, wave
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'game', 'Assets', 'Resources', 'Audio')
rng = np.random.default_rng(918)
def T(d): return np.arange(int(d*SR))/SR
def noise(d): return rng.uniform(-1, 1, int(d*SR))
def filt(x, lo=None, hi=None, order=4):
    """Periodic FFT band filter, so loops stay seamless."""
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1/SR); g = np.ones_like(f)
    if lo: g *= 1/np.sqrt(1+(lo/np.maximum(f, 1e-3))**(2*order))
    if hi: g *= 1/np.sqrt(1+(f/hi)**(2*order))
    return np.fft.irfft(F*g, len(x))
def peak(x, fr, q):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1/SR); return np.fft.irfft(F*np.exp(-((f-fr)/(fr/q))**2), len(x))
def env(d, a=.005, r=8.): t = T(d); return np.minimum(1, t/a)*np.exp(-t*r)
def norm(x, p=.85): return x/max(1e-9, np.abs(x).max())*p
def save(name, x, p=.85, q=None):
    x = norm(np.asarray(x), p); ch = 1 if x.ndim == 1 else 2; w = os.path.join(OUT, name+'.wav')
    with wave.open(w, 'wb') as f: f.setnchannels(ch); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x*32767).astype('<i2').tobytes())
def seq(*parts):
    n = max(int(t*SR)+len(x) for t, x in parts); o = np.zeros(n)
    for t, x in parts: i = int(t*SR); o[i:i+len(x)] += x
    return o
def loopify(x, f=.15):
    n = int(f*SR); a = x[:-n].copy(); k = np.linspace(0, 1, n); a[:n] = a[:n]*k**.5+x[-n:]*(1-k)**.5; return a

def engine(f0, cyl, d=1.5, rough=.25, diesel=0., dist=2.):
    """Firing pulses -> resonances. Integer cycles so it loops."""
    cycles = round(f0/2*d); n = int(round(cycles/(f0/2)*SR)); t = np.arange(n)/SR; o = np.zeros(n); per = n/cycles; r2 = np.random.default_rng(7)
    amp = 1+r2.uniform(-rough, rough, cyl); jit = r2.uniform(-.02, .02, cyl)
    for c in range(cycles):
        for k in range(cyl):
            i = int((c+(k+jit[k])/cyl)*per) % n; L = int(SR*.02); p = np.exp(-np.arange(L)/SR*260)*np.sin(2*np.pi*np.arange(L)/SR*(85+20*(k % 3))); idx = (i+np.arange(L)) % n; o[idx] += p*amp[k]
            if diesel: L2 = int(SR*.006); idx2 = (i+np.arange(L2)) % n; o[idx2] += diesel*r2.uniform(-1, 1, L2)*np.exp(-np.arange(L2)/SR*700)
    o = filt(o, 35, 2600 if diesel else 1800, 2); o = np.tanh(o*dist/np.abs(o).max()*1.5); return o+.04*filt(r2.uniform(-1, 1, n), 200, 1500)
def hz(m): return 440*2**((m-69)/12)
def ks(m, d, bright=.6, damp=.996, seed=0):
    N = max(2, int(SR/hz(m))); n = int(d*SR); r = np.random.default_rng(seed+int(m*7)); b = r.uniform(-1, 1, N); s = bright; 
    k = np.fft.rfft(b); b = np.fft.irfft(k*np.exp(-np.arange(len(k))/len(k)*(1-s)*6), N); b -= b.mean(); y = np.empty(n+2*N); y[:N] = b; prev_last = 0.; i = N
    while i < n+N:
        p = y[i-N:i]; sh = np.concatenate(([prev_last], p[:-1])); y[i:i+N] = damp*(.5*p+.5*sh) if s < .9 else damp*(.72*p+.28*sh); prev_last = p[-1]; i += N
    o = y[:n]; o[-min(n, 600):] *= np.linspace(1, 0, min(n, 600)); return o
def banjo(m, d, v=1.): x = ks(m, max(.35, d), .95, .990, 1); return v*filt(x, 300, 6500, 1)*1.2
def guitar(m, d, v=1.): return v*ks(m, d, .55, .997, 2)
def bass(m, d, v=1.): t = T(d); x = ks(m, d, .25, .998, 3)*1.3+.5*np.sin(2*np.pi*hz(m)*t)*np.exp(-t*3); return v*x
def fiddle(m, d, v=1., slide=0.):
    t = T(d); vib = 1+.006*np.sin(2*np.pi*5.6*t)*np.minimum(1, t*4); f = hz(m)*vib*2**(-slide*np.exp(-t*18)/12); ph = np.cumsum(f)/SR; x = 2*(ph % 1)-1; x = x+.4*(2*((ph*1.003) % 1)-1); x = filt(x, 250, 3800, 2)+.7*peak(x, 1100, 3)+.5*peak(x, 2600, 4); e = np.minimum(1, t/.05)*np.minimum(1, (d-t)/.06); return v*.35*x*e
def steel(m, d, v=1., slide=2.): t = T(d); f = hz(m)*2**(-slide*np.exp(-t*9)/12)*(1+.004*np.sin(2*np.pi*5*t)); ph = 2*np.pi*np.cumsum(f)/SR; return v*.4*(np.sin(ph)+.4*np.sin(2*ph)+.2*np.sin(3*ph))*np.minimum(1, t/.04)*np.exp(-t*1.1)*np.minimum(1, (d-t)/.05)
def dgtr(ms, d, v=1.): x = sum(ks(m, d, .7, .9985, 5) for m in ms); x = np.tanh(x*7); return v*.5*filt(x, 90, 4200, 2)
def kick(v=1.): t = T(.28); return v*np.sin(2*np.pi*(48*t+18*(1-np.exp(-t*38))/1.))*np.exp(-t*14)
def snare(v=1.): t = T(.2); return v*(.7*filt(noise(.2), 900, 9000)*np.exp(-t*24)+.5*np.sin(2*np.pi*190*t)*np.exp(-t*30))
def hat(v=1., o=False): d = .22 if o else .05; return v*.45*filt(noise(d), 7000)*np.exp(-T(d)*(14 if o else 70))
def brush(v=1.): return v*.4*filt(noise(.12), 2500, 9000)*np.exp(-T(.12)*30)
def jingle(v=1.): t = T(.18); return v*.3*sum(np.sin(2*np.pi*f*t) for f in (5200, 6130, 7411, 8230))*np.exp(-t*26)
def verb(x, d=1.1, wet=.18):
    n = int(d*SR); L = len(x); out = []
    for s in (1, 2): r = np.random.default_rng(s); ir = r.normal(0, 1, n)*np.exp(-np.arange(n)/SR*5.5); m = L; w = np.fft.irfft(np.fft.rfft(x, m)*np.fft.rfft(ir, m), m); out.append(x+wet*w/np.abs(w).max()*np.abs(x).max())
    return np.stack(out, 1)
class Song:
    def __init__(s, bpm, beats, swing=0.): s.b = 60/bpm; s.n = int(beats*s.b*SR); s.o = np.zeros(s.n); s.sw = swing
    def at(s, beat, x, v=1.):
        fr = beat % 1; beat = beat+(s.sw if abs(fr-.5) < .01 else 0); i = int(beat*s.b*SR); idx = (i+np.arange(len(x))) % s.n; np.add.at(s.o, idx, v*x)
    def save(s, name, wet=.16): save(name, verb(s.o, wet=wet), .8, 3)
CH = {'G': (43, [55, 59, 62, 67]), 'C': (48, [55, 60, 64, 67]), 'D': (50, [57, 62, 66, 69]), 'Em': (40, [55, 59, 64, 67]), 'A': (45, [57, 61, 64, 69]), 'E': (40, [56, 59, 64, 68]), 'Am': (45, [57, 60, 64, 69]), 'F': (41, [57, 60, 65, 69]), 'B7': (47, [57, 63, 66, 71]), 'Dm': (50, [57, 62, 65, 69])}
def bluegrass(name, chords, mel, bpm, xmas=False):
    s = Song(bpm, len(chords)*4); roll = [0, 2, 3, 1, 2, 3, 0, 3]
    for b, c in enumerate(chords):
        root, tones = CH[c]; r = [0, 1, 2, 3] ; 
        for i in range(8): n = tones[roll[(i+b*3) % 8]]+(12 if i in (2, 5) and b % 2 else 0); s.at(b*4+i*.5, banjo(n, .5), .34)
        for i, m in enumerate((root, root+7 if root+7 < 56 else root-5)): s.at(b*4+i*2, bass(m, s.b*1.7), .75)
        for i in (1, 3): [s.at(b*4+i+.012*k, guitar(n, .35), .20) for k, n in enumerate(tones)]; s.at(b*4+i, brush(), .7)
        s.at(b*4, kick(), .35); s.at(b*4+2, kick(), .3)
        if xmas: [s.at(b*4+i*.5, jingle(1 if i % 2 == 0 else .5), .5) for i in range(8)]
    for t, m, d in mel: s.at(t, fiddle(m, d*s.b*.95, slide=.8), .55)
    s.save(name)

def g_sfx():
    save('engine_small', engine(24, 4, rough=.35), .7); save('engine_truck', engine(20, 6, rough=.2, diesel=.35), .75); save('engine_big', engine(16, 6, rough=.12, diesel=.6, dist=3), .8); save('engine_car', engine(30, 4, rough=.08, dist=1.3), .5)
    d = 2.; t = T(d); save('winch', np.tanh(1.5*(.5*np.sign(np.sin(2*np.pi*98*t))*.4+np.sin(2*np.pi*196*t)+.5*np.sin(2*np.pi*588*t+2*np.sin(2*np.pi*12*t))))*.6+.3*filt(noise(d), 1500, 5000)*(.6+.4*np.sin(2*np.pi*24*t)), .5)
    save('hydraulic', np.sin(2*np.pi*310*t+.6*np.sin(2*np.pi*50*t))+.4*np.sin(2*np.pi*620*t)+.25*filt(noise(d), 800, 4000), .4)
    save('rain', filt(noise(3.), 900, 9000, 1)+.6*filt(noise(3.)*(rng.random(3*SR) > .996), 1500, 7000)*12, .5); save('wind', filt(noise(3.), 60, 420, 1), .6); save('road', filt(noise(2.), 80, 700, 1), .6); save('river', filt(noise(3.), 300, 2500, 1), .4)
    skid = filt(noise(1.), 700, 2600)*.5+sum(peak(noise(1.), f, 28) for f in (880, 1130, 1420))*6; save('skid', skid, .6)
    def clank(fs, d, dec): t = T(d); return sum(np.sin(2*np.pi*f*t+i)*np.exp(-t*(dec+i*2)) for i, f in enumerate(fs))+.8*filt(noise(d), 1500)*np.exp(-t*60)
    save('clank', clank((310, 733, 1187, 1911, 2790), .7, 9)); save('latch', seq((0, clank((900, 2100, 3300), .15, 40)), (.09, clank((600, 1500, 2700), .25, 25)))); save('chain', seq(*[(i*.055+rng.uniform(0, .02), clank((rng.uniform(1500, 2500), rng.uniform(3000, 4500)), .12, 35)*rng.uniform(.4, 1)) for i in range(12)]))
    t = T(1.1); save('crash_big', filt(noise(1.1), 40, 5000, 1)*np.exp(-t*5)*1.5+np.sin(2*np.pi*55*t)*np.exp(-t*8)+seq((0, clank((210, 480, 910, 1500), 1.1, 5)*.5))[:len(t)]+seq(*[(rng.uniform(.1, .7), .25*clank((rng.uniform(2500, 6000), rng.uniform(4000, 8000)), .15, 30)) for _ in range(16)], (0, np.zeros(len(t))))[:len(t)])
    t = T(.45); save('crash_small', filt(noise(.45), 80, 3500, 1)*np.exp(-t*13)+.4*clank((260, 610, 1330), .45, 14)); save('thud', np.sin(2*np.pi*(70*t-40*t*t))*np.exp(-t*12)+.3*filt(noise(.45), 40, 500)*np.exp(-t*18))
    t = T(.9); h = lambda fs, d=.9: sum((2*((f*T(d)) % 1)-1) for f in fs)*np.minimum(1, T(d)/.03)*np.minimum(1, (d-T(d))/.06)
    save('horn_small', filt(h((415, 523), .5), 200, 3500)); save('horn_air', np.tanh(filt(h((233, 277, 349, 466), 1.3), 120, 3200)*1.4)); 
    cuc = [(60, .14), (60, .14), (60, .14), (65, .42), (69, .28), (60, .14), (60, .14), (60, .14), (65, .42), (69, .5)]; tt = 0; parts = []
    for m, d in cuc: parts.append((tt, filt(h((hz(m), hz(m)*1.5), d*.95), 200, 3800))); tt += d
    save('horn_cucaracha', seq(*parts)); save('horn_goose', np.tanh(3*sum(peak((2*((330*2**(-.25*T(.35)*3)*T(.35)) % 1)-1), f, 4) for f in (900, 1500, 2400)))*np.minimum(1, T(.35)/.02)*np.minimum(1, (.35-T(.35))/.05))
    save('airbrake', filt(noise(.7), 1800, 9000, 1)*np.exp(-T(.7)*7)*np.minimum(1, T(.7)/.01)); t = T(4.); f = 420+260*np.sin(2*np.pi*t/8)**2; save('siren_tornado', np.sin(2*np.pi*np.cumsum(320+230*np.sin(np.pi*t/4)**2)/SR)+.5*np.sin(4*np.pi*np.cumsum(320+230*np.sin(np.pi*t/4)**2)/SR), .5)
    t = T(2.); save('siren_police', np.sign(np.sin(2*np.pi*np.cumsum(700+400*np.sin(2*np.pi*t/2-1.57))/SR))*.5, .35); save('beep_reverse', np.concatenate([np.sign(np.sin(2*np.pi*1250*T(.45)))*.4, np.zeros(int(.45*SR))]), .25)
    save('radio_on', seq((0, .7*filt(noise(.12), 900, 4000)), (.1, .4*np.sin(2*np.pi*1400*T(.06)))), .4); save('radio_off', filt(noise(.14), 900, 4000)*np.linspace(1, .2, int(.14*SR)), .35); save('phone', seq(*[(i*.09, np.sin(2*np.pi*(1040 if i % 2 else 1310)*T(.085))*np.hanning(int(.085*SR))) for i in range(10)]), .4)
    save('click', np.sin(2*np.pi*900*T(.04))*np.exp(-T(.04)*120), .4); save('hover', np.sin(2*np.pi*1500*T(.02))*np.exp(-T(.02)*200), .15); b = lambda f, d=.9, r=5: sum(np.sin(2*np.pi*f*k*T(d))*np.exp(-T(d)*r*k)/k for k in (1, 2.76, 5.4))
    save('cash', seq((0, .6*clank((800, 1900, 3100), .12, 40)), (.10, b(2093, .8)), (.17, b(2637, 1.))), .6); save('success', seq(*[(i*.10, banjo(m, .9)) for i, m in enumerate((67, 71, 74, 79))], (.42, sum(fiddle(m, .8) for m in (67, 71, 74, 79)))), .7); save('levelup', seq(*[(i*.09, banjo(m, .8)) for i, m in enumerate((67, 69, 71, 74, 76, 79, 83, 86))], (.75, sum(fiddle(m, 1.3) for m in (67, 74, 79, 83, 86)))), .75)
    def trom(m, d, bend=0): t = T(d); f = hz(m)*2**(bend*t/d/12)*(1+.012*np.sin(2*np.pi*6*t)*(d > .5)); x = 2*((np.cumsum(f)/SR) % 1)-1; return filt(x, 80, 1400, 1)*np.minimum(1, t/.04)*np.minimum(1, (d-t)/.08)
    save('fail', seq((0, trom(58, .33)), (.36, trom(57, .33)), (.72, trom(56, .33)), (1.08, trom(55, 1.3, -2))), .7); save('boing', np.sin(2*np.pi*np.cumsum(180+260*np.abs(np.sin(2*np.pi*7*T(.7)))*np.exp(-T(.7)*3))/SR)*np.exp(-T(.7)*5), .6)
    def vox(f0, forms, d, noisea=.05): t = T(d); ph = np.cumsum(f0)/SR; s = (2*(ph % 1)-1)+noisea*rng.uniform(-1, 1, len(t)); return sum(peak(s, f, q)*a for f, q, a in forms)*np.minimum(1, t/.05)*np.minimum(1, (d-t)/.1)
    t = T(1.4); save('moo', vox(150-40*np.sin(np.pi*t/1.4)*-1+3*np.sin(2*np.pi*20*t), ((320, 2.5, 1.), (750, 4, .6), (2200, 5, .15)), 1.4)); t = T(.18); bk = vox(380-900*t, ((700, 2, 1.), (1500, 3, .7)), .18, .6); save('bark', seq((0, bk), (.26, bk*.9))); save('goose', seq((0, np.tanh(3*vox(420-250*T(.22), ((950, 3, 1.), (2100, 4, .8)), .22, .3))), (.3, np.tanh(3*vox(470-250*T(.26), ((950, 3, 1.), (2100, 4, .8)), .26, .3)))))
    save('zap', filt(noise(.35)*(np.sign(np.sin(2*np.pi*60*T(.35)))+1), 1500)*np.exp(-T(.35)*7), .6); t = T(1.6); save('pour', sum(np.sin(2*np.pi*np.cumsum(500+300*np.sin(2*np.pi*(5+i)*t+i)+90*filt(rng.uniform(-1, 1, len(t)), 2, 12)*20)/SR)*(.5+.5*np.sin(2*np.pi*(6+i*1.7)*t)) for i in range(3))+filt(noise(1.6), 600, 3000), .4); save('ratchet', seq(*[(i*.045, clank((1800, 3200), .04, 90)) for i in range(7)]), .5); save('impact', seq(*[(i*.035, clank((500, 1300, 2600), .05, 60)+.3*kick()[:int(.05*SR)]) for i in range(12)]), .5)
    [save(f'step{i}', filt(noise(.1), 150, 1800+400*i)*np.exp(-T(.1)*50), .3) for i in range(3)]; save('splash', filt(noise(1.), 300, 6000, 1)*np.exp(-T(1.)*4), .7); save('strap', seq(*[(i*.07, filt(noise(.05), 2000, 6000)*np.exp(-T(.05)*60)) for i in range(5)], (.4, clank((700, 1700), .15, 30))), .5); save('snap', seq((0, 2*filt(noise(.05), 500)*np.exp(-T(.05)*40)), (.02, np.sin(2*np.pi*np.cumsum(900-700*T(.5))/SR)*np.exp(-T(.5)*7))), .8); save('thunder', filt(noise(3.5), 25, 260, 1)*np.exp(-T(3.5)*1.2)*(1+.6*np.sin(2*np.pi*3*T(3.5))), .8); save('whoosh', filt(noise(.4), 400, 3000)*np.sin(np.pi*T(.4)/.4)**2, .4); save('start', seq((0, sum(peak(noise(.8), f, 6) for f in (160, 320, 700))*(1+.8*np.sin(2*np.pi*9*T(.8)))), (.75, np.resize(engine(26, 6, rough=.3, diesel=.3), int(.8*SR))*np.linspace(1, .2, int(.8*SR)))), .6); save('tada', seq((0, sum(trom(m, .16) for m in (60, 64, 67))), (.2, sum(trom(m, .8) for m in (60, 64, 67, 72)))), .6); save('gavel', seq((0, clank((420, 900), .2, 30)), (.22, clank((420, 900), .3, 30))), .6)
def g_voice():
    """Gibberish syllables; pitched per character in game."""
    V = {'a': (730, 1090, 2440), 'e': (530, 1840, 2480), 'i': (300, 2250, 3000), 'o': (570, 840, 2410), 'u': (320, 900, 2240), 'aw': (590, 880, 2540), 'er': (490, 1350, 1690), 'ay': (480, 2000, 2700)}
    i = 0
    for v, F in V.items():
        for c in ('b', 's', 'n'):
            d = .13; t = T(d); f0 = 150*(1+.18*np.sin(np.pi*t/d)*(1 if i % 2 else -1)); s = 2*((np.cumsum(f0)/SR) % 1)-1+.04*noise(d)[:len(t)]; x = peak(s, F[0], 2.6)+.7*peak(s, F[1], 5)+.3*peak(s, F[2], 7); x *= np.minimum(1, t/.012)*np.minimum(1, (d-t)/.035)
            if c == 's': n = int(.04*SR); x = np.concatenate([.12*filt(noise(.04), 4000)[:n]*np.abs(x).max()*3, x])
            if c == 'n': x[:900] = filt(x, 80, 500)[:900]
            if c == 'b': x[:200] += np.abs(x).max()*.6*np.hanning(200)
            save(f'v{i}', x, .7); i += 1
def g_music1():  # title + K-TOW
    ch = 'G G C G G G D D G G C G G D G G'.split()+'Em Em C G Em C D D G G C G G D G G'.split()
    m = []; a = [(0, 71, .5), (.5, 74, .5), (1, 79, 1), (2, 76, .5), (2.5, 74, .5), (3, 71, 1), (4, 69, .5), (4.5, 71, .5), (5, 67, 2), (8, 76, .5), (8.5, 79, .5), (9, 81, 1), (10, 79, .5), (10.5, 76, .5), (11, 74, 1), (12, 71, .5), (12.5, 69, .5), (13, 67, 2.5)]
    b = [(0, 71, .5), (.5, 74, .5), (1, 79, 1), (2, 76, .5), (2.5, 74, .5), (3, 71, 1), (4, 74, 1.5), (5.5, 76, .5), (6, 74, 1), (8, 71, .5), (8.5, 69, .5), (9, 67, 1), (10, 69, 1), (11, 66, 1), (12, 67, 3)]; c = [(0, 76, 1.5), (1.5, 79, .5), (2, 83, 2), (4, 81, .5), (4.5, 79, .5), (5, 76, 1), (6, 74, 2), (8, 76, 1), (9, 79, 1), (10, 76, 1), (11, 74, 1), (12, 72, .5), (12.5, 74, .5), (13, 69, 3)]
    for o, p in ((0, a), (16, b), (32, a), (48, b), (64, c), (96, a), (112, b)): m += [(o+t, n, d) for t, n, d in p]
    bluegrass('music_hook', ch, m, 152)
def g_music2():  # red dirt shuffle
    ch = 'A A D A E D A E'.split()*2+'D D A A D D E E'.split(); s = Song(92, len(ch)*4, .16)
    for b, c in enumerate(ch):
        r, tn = CH[c]; [s.at(b*4+i, bass(m, s.b*.9), .8) for i, m in enumerate((r, r+4 if c in 'ADE' else r+3, r+7 if r < 46 else r-5, r+9 if r < 46 else r-3))]
        for i in range(4): s.at(b*4+i, hat(.8)); s.at(b*4+i+.5, hat(.5))
        s.at(b*4, kick(.9)); s.at(b*4+2, kick(.7)); s.at(b*4+1, snare(.55)); s.at(b*4+3, snare(.6)); [s.at(b*4+i+.5, guitar(n, .3), .22) for i in (0, 1, 2, 3) for n in tn[1:]]
        [s.at(b*4+x, steel(n+12, s.b*y, slide=sl), .42) for x, n, y, sl in (((0, tn[2], 2.5, 2), (2.5, tn[1], 1.4, -1)) if b % 2 == 0 else ((.5, tn[3], 1.4, 2), (2, tn[2], 2, 1)))]
    s.save('music_reddirt', .22)
def g_music3():  # the wreck: garage rock
    ch = 'E E E E A A E E B7 A E E'.split()*2; s = Song(138, len(ch)*4)
    for b, c in enumerate(ch):
        r = CH[c][0]; r = r if r < 46 else r-0; [s.at(b*4+t, dgtr((r+dn, r+7+dn), s.b*d), .42) for t, dn, d in ((0, 0, .9), (1, 0, .4), (1.5, 3, .4), (2, 5, .9), (3, 3, .45), (3.5, 0, .45))]; [s.at(b*4+i*.5, bass(r, s.b*.5), .6) for i in range(8)]; [s.at(b*4+i*.5, hat(.7, i == 7)) for i in range(8)]; [s.at(b*4+t, kick()) for t in (0, 1.5, 2)]; [s.at(b*4+t, snare(.9)) for t in (1, 3)]
        if b % 4 == 3: [s.at(b*4+2+i*.25, snare(.4+.12*i)) for i in range(8)]
        if b >= 12: [s.at(b*4+t, dgtr((n+24,), s.b*d), .30) for t, n, d in ((0, 40, .5), (.5, 43, .5), (1, 45, 1), (2, 46, .5), (2.5, 45, .5), (3, 43, .5), (3.5, 40, .5))]
    s.save('music_wreck', .10)
def g_music4():  # smooth traffic: hold-music bossa
    ch = 'Am Dm G C F Dm E Am'.split()*2; s = Song(118, len(ch)*4); ep = lambda m, d, v=1.: v*.35*(np.sin(2*np.pi*hz(m)*T(d)+1.4*np.exp(-T(d)*6)*np.sin(2*np.pi*hz(m)*2*T(d))))*np.exp(-T(d)*2.2)*np.minimum(1, (d-T(d))/.03); fl = lambda m, d, v=1.: v*.4*(np.sin(2*np.pi*np.cumsum(hz(m)*(1+.006*np.sin(2*np.pi*5*T(d))*np.minimum(1, T(d)*3)))/SR)+.08*filt(rng.uniform(-1, 1, int(d*SR)), 1500, 5000))*np.minimum(1, T(d)/.05)*np.minimum(1, (d-T(d))/.06)
    ml = [76, 74, 72, 69, 77, 76, 74, 71, 72, 74, 76, 79, 77, 76, 72, 69]
    for b, c in enumerate(ch):
        r, tn = CH[c]; [s.at(b*4+t, bass(r+x, s.b*1.2), .6) for t, x in ((0, 0), (1.5, 7 if r < 46 else -5), (2, 7 if r < 46 else -5), (3.5, 0))]; [s.at(b*4+t, ep(n+0, .8), .5) for t in (0, 1.5, 3) for n in tn]; [s.at(b*4+i*.5, brush(.5 if i % 2 else .8)) for i in range(8)]; [s.at(b*4+t, .4*np.sin(2*np.pi*1700*T(.03))*np.exp(-T(.03)*150)) for t in (0, 1.5, 3)]
        s.at(b*4+.5, fl(ml[b], s.b*1.4)); s.at(b*4+2, fl(ml[b]+(2 if b % 3 else -2), s.b*.5)); s.at(b*4+2.5, fl(ml[b], s.b*1.3))
    s.save('music_smooth', .25)
def g_music5():  # banjo jingle bells (1857, public domain, still slaps)
    v = [(0, 71, 1), (1, 71, 1), (2, 71, 2), (4, 71, 1), (5, 71, 1), (6, 71, 2), (8, 71, 1), (9, 74, 1), (10, 67, 1.5), (11.5, 69, .5), (12, 71, 4), (16, 72, 1), (17, 72, 1), (18, 72, 1.5), (19.5, 72, .5), (20, 72, 1), (21, 71, 1), (22, 71, 1), (23, 71, .5), (23.5, 71, .5)]
    e1 = [(24, 71, 1), (25, 69, 1), (26, 69, 1), (27, 71, 1), (28, 69, 2), (30, 74, 2)]; e2 = [(24, 74, 1), (25, 74, 1), (26, 72, 1), (27, 69, 1), (28, 67, 4)]; ver = [(0, 62, 1), (1, 71, 1), (2, 69, 1), (3, 67, 1), (4, 62, 3), (7, 62, .5), (7.5, 62, .5), (8, 62, 1), (9, 71, 1), (10, 69, 1), (11, 67, 1), (12, 64, 4), (16, 64, 1), (17, 72, 1), (18, 71, 1), (19, 69, 1), (20, 66, 4), (24, 74, 1), (25, 74, 1), (26, 72, 1), (27, 69, 1), (28, 71, 4)]
    m = [(t, n, d) for t, n, d in v+e1]+[(32+t, n, d) for t, n, d in v+e2]+[(64+t, n+12, d) for t, n, d in ver]; ch = 'G G G G C G A D'.split()+'G G G G C G D G'.split()+'G G G C C D D G'.split(); bluegrass('music_jingle', ch, m, 168, True)
def g_music6():  # recovery tension
    ch = ['Em', 'Em', 'C', 'B7']*2; s = Song(112, len(ch)*4)
    for b, c in enumerate(ch):
        r, tn = CH[c]; [s.at(b*4+i*.5, bass(r, s.b*.45), .8 if i % 2 == 0 else .5) for i in range(8)]; [s.at(b*4+i*.25, brush(.7 if i % 4 == 0 else .3)) for i in range(16)]; s.at(b*4, kick()); s.at(b*4+2.5, kick(.7)); s.at(b*4+2, snare(.3)); [s.at(b*4+t, banjo(tn[k], .6), .4) for t, k in ((0, 0), (.75, 2), (1.5, 3), (2.25, 1), (3, 2), (3.5, 3))]
        if b % 2: s.at(b*4, steel(tn[2]+12, s.b*3.5, slide=-1), .3)
    s.save('music_tension', .3)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); G = {k[2:]: v for k, v in list(globals().items()) if k.startswith('g_')}
    for g in (sys.argv[1:] or G): G[g]()
