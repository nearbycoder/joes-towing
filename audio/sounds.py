#!/usr/bin/env python3
"""Makes the sound effects with MOSS-SoundEffect v2.0 (Apache 2.0) on a Mac.

    python sounds.py make [names]   # several takes of each -> ../builds/sounds/<name>-<take>.wav
    python sounds.py master         # the takes chosen in PICK -> ../game/Assets/Resources/Audio/<name>.wav

Needs the moss_soundeffect_v2 package from github.com/OpenMOSS/MOSS-TTS, soundfile and scipy. The beeps and jingles that are
meant to sound like a machine still come from make_audio.py."""
import os, sys, json
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); RAW = os.path.join(HERE, '../builds/sounds'); OUT = os.path.join(HERE, '../game/Assets/Resources/Audio'); SR = 44100
NO = 'music, background music, speech, talking, human voice, singing, heavy reverb, echo, distortion, clipping'
# name: (what it is, seconds to make, seconds to keep, loudness 0-1). L = it loops.
L = 'loop'
S = {
 'engine_small': ('Close-up dry recording of a small four cylinder car engine with a tired rattling muffler, idling at a constant steady RPM, no revving, no speech, no music.', 6, L, .7),
 'engine_car':   ('Four cylinder gasoline car engine idling smoothly under the hood, steady light mechanical purr and soft exhaust hum, constant RPM, dry close mic, no speech, no music.', 6, L, .6),
 'engine_truck': ('Close-up dry recording of a six cylinder diesel work truck engine idling at a constant steady RPM, deep clattering diesel rumble, no revving, no speech, no music.', 6, L, .75),
 'engine_big':   ('Close-up dry recording of a huge semi truck diesel engine idling at a constant steady RPM, very deep powerful throbbing rumble, no revving, no speech, no music.', 6, L, .8),
 'winch':        ('Electric winch motor on a tow truck pulling a heavy load under strain, steady constant whine with a taut steel cable winding on the drum, close, dry, no speech, no music.', 6, L, .5),
 'hydraulic':    ('Hydraulic pump and lift cylinder on a tow truck working at a constant steady speed, whirring hum and fluid hiss, close, dry, no speech, no music.', 6, L, .45),
 'skid':         ('Loud rubber car tires squealing and skidding hard on dry asphalt during a sharp drift, rough abrasive rubber friction screech, continuous, dry close mic, no crash, no speech, no music.', 5, L, .6),
 'road':         ('Steady tire and road noise from inside a truck cab driving at highway speed, constant low rumble and hiss of tires on asphalt, no engine, no speech, no music.', 6, L, .45),
 'rain':         ('Steady rain falling on asphalt and on a metal car roof, constant even downpour, no thunder, no speech, no music.', 8, L, .5),
 'wind':         ('Steady wind blowing across an open prairie, constant soft gusty whoosh, no birds, no speech, no music.', 8, L, .45),
 'river':        ('Slow wide river water flowing and lapping, steady constant gentle gurgle, no birds, no speech, no music.', 7, L, .45),
 'amb_day':      ('Quiet American suburban neighborhood in the daytime, sparrows and a mockingbird chirping, very distant soft traffic hum, gentle breeze in leaves, no speech, no music.', 12, L, .35),
 'amb_night':    ('Warm summer night in Oklahoma, steady crickets and cicadas chirping, very faint distant highway, no speech, no music.', 12, L, .35),
 'siren_tornado':('American outdoor tornado warning siren, one long steady mechanical wail holding its pitch, heard across a town, no speech, no music.', 10, L, .6),
 'siren_police': ('A single American police car wail siren rising and falling smoothly at a steady volume, outdoors, no traffic, no speech, no music.', 8, L, .5),
 'clank':        ('One heavy steel tow hook clanking onto a metal frame, single solid metallic clank, close, dry, no speech.', 1.6, .9, .7),
 'latch':        ('One heavy metal latch snapping shut with a solid double click, close, dry, no speech.', 1.2, .5, .6),
 'chain':        ('Heavy steel tow chain rattling and dragging as it is picked up, short, close, dry, no speech.', 1.8, 1.1, .6),
 'ratchet':      ('A ratchet strap handle being cranked twice, crisp metallic clicking, close, dry, no speech.', 1.2, .5, .55),
 'strap':        ('A cargo strap being pulled tight, quick nylon zip then a firm snap, close, dry, no speech.', 1.4, .8, .55),
 'snap':         ('A taut steel cable snapping under tension with a loud metallic twang and whip crack, close, dry, no speech.', 1.8, 1.1, .75),
 'crash_big':    ('Violent car crash, loud crunch of crumpling sheet metal, shattering glass and falling debris, punchy immediate hit, dry, no speech, no siren.', 2.6, 2.1, .9),
 'crash_small':  ('Small fender bender, short dull crunch of a car bumper and a bit of plastic breaking, immediate hit, dry, no speech.', 1.6, .9, .75),
 'thud':         ('One dull heavy thump of a big object landing on dirt, short, close, dry, no speech.', 1.2, .6, .75),
 'impact':       ('One hollow metal body panel being hit hard, short deep bang, close, dry, no speech.', 1.2, .7, .75),
 'splash':       ('Something heavy falling into a river, one big water splash, close, no speech.', 2, 1.5, .7),
 'horn_small':   ('One short friendly beep of an ordinary American car horn, outdoors, dry, no speech.', 1.4, .7, .6),
 'horn_air':     ('One long powerful blast of a semi truck air horn, loud brassy dual tone chord, outdoors, dry, no speech.', 2.4, 1.8, .8),
 'airbrake':     ('Truck air brakes releasing, one sharp burst of compressed air, pssshh, close, dry, no speech.', 1.6, 1.1, .6),
 'start':        ('Old pickup truck engine being started, the starter motor cranks for a second and the engine catches and settles, close, dry, no speech.', 2.8, 2.4, .7),
 'phone':        ('An old bell desk telephone ringing once, short loud mechanical bell ring, close, dry, no speech.', 2, 1.3, .5),
 'cash':         ('Antique cash register opening, ka-ching, bell and drawer, one time, close, dry, no speech.', 1.8, 1.3, .6),
 'thunder':      ('One loud crack of thunder with a long deep rolling rumble, outdoors, no rain, no speech.', 6, 5.2, .8),
 'pour':         ('Coffee being poured from a pot into a ceramic mug, close, dry, no speech.', 2.4, 1.9, .5),
 'moo':          ('One cow mooing once, loud, clear and a bit offended, outdoors, close, no speech.', 2.4, 2, .7),
 'goose':        ('One angry goose honking twice, close, outdoors, no speech.', 1.4, 1, .65),
 'bark':         ('One medium dog barking twice, close, outdoors, no speech.', 1.4, .9, .65),
 'whoosh':       ('One quick soft whoosh of air passing by, short, dry, no speech.', 1.2, .6, .45),
 'zap':          ('One short electric spark zap, crackling high voltage arc, close, dry, no speech.', 1.2, .6, .6),
 'boing':        ('One cartoon spring boing, wobbling metal door stopper, funny, close, dry, no speech.', 1.5, 1, .6),
 'fail':         ('Sad trombone playing wah wah wah waaah, comedic failure sound, dry, no speech.', 3.4, 3, .6),
 'gavel':        ('Wooden judge gavel knocking twice on a sound block, close, dry, no speech.', 1.4, .9, .65),
 'door_open':    ('Old truck door opening with a creak and a clunk, close, dry, no speech.', 1.6, 1, .55),
 'door_shut':    ('Heavy truck door slamming shut once, solid clunk, close, dry, no speech.', 1.4, .8, .65),
 'glass':        ('A car window shattering, bright burst of falling safety glass pieces, dry, no speech.', 1.8, 1.3, .6),
 'radio_on':     ('Walkie talkie button press, very short click and burst of radio static, close, dry, no voices, no speech.', 1.2, .28, .4),
 'radio_off':    ('Walkie talkie button release, very short squelch tail and click, close, dry, no voices, no speech.', 1.2, .28, .4),
 'step':         ('Work boots walking slowly on asphalt, five clear separate footsteps, close, dry, no speech.', 4, 'steps', .3),
}
PICK = json.load(open(f'{HERE}/sounds.json')) if os.path.exists(f'{HERE}/sounds.json') else {}      # name -> take

def make(names, takes=4, steps=60):
    os.environ['TORCHDYNAMO_DISABLE'] = '1'; os.environ['PYTORCH_ENABLE_MPS_FALLBACK'] = '1'
    import torch
    if not hasattr(torch.jit, 'script'): torch.jit.script = lambda f, *a, **k: f      # newer torch dropped it; the function works fine unscripted
    from moss_soundeffect_v2 import MossSoundEffectPipeline
    dev = 'mps' if torch.backends.mps.is_available() else 'cpu'; p = MossSoundEffectPipeline.from_pretrained('OpenMOSS-Team/MOSS-SoundEffect-v2.0', torch_dtype=torch.bfloat16, device=dev, token=False); p.vae.to(dtype=torch.float32); os.makedirs(RAW, exist_ok=True)
    for n in names or S:
        what, sec, _, _ = S[n]
        for k in range(takes):
            f = f'{RAW}/{n}-{k}.wav'
            if os.path.exists(f): continue
            a = p(prompt=what, seconds=float(sec), num_inference_steps=steps, cfg_scale=4.0, sigma_shift=5.0, seed=sum(map(ord, n)) * 10 + k, negative_prompt=NO, max_inference_seconds=max(10, int(sec) + 1)); sf.write(f, a[0, 0].detach().cpu().float().numpy(), p.sample_rate, subtype='PCM_16'); print(n, k, flush=True)
            if dev == 'mps': torch.mps.empty_cache()

def level(a, w=441): n = len(a) // w; return np.sqrt((a[:n * w].reshape(n, w) ** 2).mean(1) + 1e-12)
def finish(n, k):
    """One take, cut and levelled."""
    from scipy.signal import resample_poly, butter, sosfilt
    a, sr = sf.read(f'{RAW}/{n}-{k}.wav', dtype='float32'); a = a.mean(1) if a.ndim > 1 else a; a = resample_poly(a, 147, 160) if sr == 48000 else a; _, _, keep, vol = S[n]; a = sosfilt(butter(2, 28, 'high', fs=SR, output='sos'), a).astype(np.float32)
    if keep == L:
        # the steadiest stretch, with its end folded over its beginning
        e = level(a, SR // 10); f = int(.45 * SR); want = min(len(a) - f - SR // 2, int((11 if n.startswith('amb') else 8 if S[n][1] >= 10 else 4) * SR)); best = min(range(3, max(4, len(e) - (want + f) // (SR // 10) - 1)), key=lambda i: np.std(np.log(e[i:i + (want + f) // (SR // 10)]))); i = best * (SR // 10); x = a[i:i + want + f].copy(); t = np.linspace(0, np.pi / 2, f); x[:f] = x[:f] * np.sin(t) + x[want:want + f] * np.cos(t); x = x[:want]
        # level out slow swells, so nobody hears it come round
        if not n.startswith(('siren', 'amb', 'river', 'wind')): e = np.convolve(np.pad(level(x, 2205), 6, 'wrap'), np.ones(13) / 13, 'valid'); g = np.interp(np.arange(len(x)), np.arange(len(e)) * 2205 + 1102, np.median(e) / np.maximum(e, np.median(e) * .3)); x = x * g
        r = np.sqrt((x ** 2).mean()); return [(n, np.clip(x * (.30 * vol / r), -.95, .95))]
    e = level(a); on = np.where(e > e.max() * (.10 if n != 'thunder' else .04))[0]; a = a[max(0, on[0] - 1) * 441:]
    if keep == 'steps':
        e = level(a); out = []; i = 0
        while i < len(e) and len(out) < 3:
            if e[i] > e.max() * .35: x = a[max(0, i - 1) * 441:(i + 17) * 441].copy(); m = len(x) // 2; x[m:] *= np.linspace(1, 0, len(x) - m); out.append((f'step{len(out)}', x / np.abs(x).max() * vol)); i += 25
            i += 1
        return out
    x = a[:int(keep * SR)].copy(); f = int(len(x) * .3); x[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 1.5; x[:60] *= np.linspace(0, 1, 60); return [(n, x / np.abs(x).max() * vol)]
def master():
    for n in S:
        if n not in PICK: print('no take chosen for', n); continue
        for name, x in finish(n, PICK[n]): sf.write(f'{OUT}/{name}.wav', x, SR, subtype='PCM_16')

if __name__ == '__main__': make(sys.argv[2:]) if sys.argv[1:2] == ['make'] else master()
