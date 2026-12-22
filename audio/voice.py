#!/usr/bin/env python3
"""Records every line in lines.json with Qwen3-TTS (Apache 2.0) on a Mac, checks each take with Whisper, and re-records the bad ones.

    python lines.py                 # find the lines
    python voice.py cast            # once: audition the voices described in cast.py -> voices/<who>.flac
    python voice.py again           # have another go at every line the checker did not like
    python voice.py                 # record whatever is missing -> ../game/Assets/Resources/Voice/<hash>.mp3

Needs: pip install mlx-audio mlx-whisper soundfile, and ffmpeg. Takes are kept in ../builds/voice so only new lines are recorded again."""
import sys, os, re, json, time, difflib, subprocess, tempfile
import numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); RAW = os.path.join(HERE, '../builds/voice'); OUT = os.path.join(HERE, '../game/Assets/Resources/Voice'); REF = os.path.join(HERE, 'voices')
sys.path.insert(0, HERE)
from cast import CAST
DESIGN, CLONE, EAR = 'mlx-community/Qwen3-TTS-12Hz-1.7B-VoiceDesign-bf16', 'mlx-community/Qwen3-TTS-12Hz-1.7B-Base-bf16', 'mlx-community/whisper-large-v3-turbo'
SR = 24000

def key(who, text):
    h = 0xcbf29ce484222325
    for b in f'{who}|{text}'.encode(): h = ((h ^ b) * 0x100000001b3) & 0xffffffffffffffff
    return f'{h:016x}'

SAY = [(r'P\.E\.T\.S\.?', 'Pets'), (r'\bPETS\b', 'Pets'), (r'\bBA\b', 'B.A.'), (r'I-44', 'I forty-four'), (r'\b2094\b', 'twenty ninety-four'), (r'\b2097\b', 'twenty ninety-seven'), (r'99%', 'ninety-nine percent'), (r'41%', 'forty-one percent'), (r'\b11th\b', 'Eleventh'), (r'\b21st\b', 'Twenty-first'), (r'--', ','), (r'~', ''), (r"(?<![A-Za-z])'([^']+?)'(?![A-Za-z])", r'\1'), (r'^\.\.\.\s*', ''), (r'\.\.\.', '... '), (r'&', 'and')]
def say(t):
    for a, b in SAY: t = re.sub(a, b, t)
    t = re.sub(r'\b[A-Z]{4,}\b', lambda m: m[0] if len(m[0]) < 9 else m[0].capitalize(), t)
    t = re.sub(r'\s+', ' ', t).strip(); return t if t[-1:] in '.!?' else t.rstrip(',') + '.'

NUM = {'0':'zero','1':'one','2':'two','3':'three','4':'four','5':'five','6':'six','7':'seven','8':'eight','9':'nine','10':'ten','11th':'eleventh','21st':'twentyfirst','okay':'ok','gonna':'goingto','alright':'allright'}
def norm(s): return ''.join(NUM.get(w, w) for w in re.sub(r"[^a-z0-9 ]", '', s.lower().replace('-', ' ')).split())
NUMBERS = re.compile(r'\b(hundred|thousand|ninety|eighty|seventy|sixty|fifty|forty|thirty|twenty|fourteen|eleven|eleventh|percent)\b|\d', re.I)
def alike(a, b):
    """How much of the line made it. Whisper writes numbers as digits, so those words do not count."""
    if NUMBERS.search(a) or NUMBERS.search(b): a, b = (re.sub(r'\b(one|two|three|four|five|six|seven|eight|nine|ten|and|dollars?|bucks)\b|[$%]', ' ', NUMBERS.sub(' ', re.sub(r'\d[\d,.]*\w*', ' ', x.replace('-', ' ')))) for x in (a, b))
    return difflib.SequenceMatcher(None, norm(a), norm(b), autojunk=False).ratio()

def trim(a):
    """Cut the silence off both ends and even out the level."""
    w = int(.01 * SR); n = len(a) // w; r = np.sqrt((a[:n*w].reshape(n, w) ** 2).mean(1) + 1e-12); on = np.where(r > max(.006, r.max() * .03))[0]
    if len(on) == 0: return a
    a = a[max(0, (on[0] - 4) * w):min(len(a), (on[-1] + 12) * w)].copy(); f = min(len(a) // 4, int(.012 * SR)); a[:f] *= np.linspace(0, 1, f); a[-f:] *= np.linspace(1, 0, f)
    return a

def pitch(a):
    n = int(.04 * SR); o = []
    for i in range(0, len(a) - n, n):
        x = a[i:i+n] * np.hanning(n)
        if np.sqrt((x ** 2).mean()) < .012: continue
        r = np.fft.irfft(np.abs(np.fft.rfft(x, 4 * n)) ** 2)[:n]; lo, hi = SR // 420, SR // 60; k = lo + int(np.argmax(r[lo:hi]))
        if r[k] > .45 * r[0]: o.append(SR / k)
    return float(np.median(o)) if len(o) > 3 else 0

def cast():
    import mlx.core as mx
    from mlx_audio.tts.utils import load_model
    m = load_model(DESIGN); os.makedirs(REF, exist_ok=True)
    for who, (desc, line) in CAST.items():
        for seed in range(100, 103):
            p = f'{REF}/{who}-{seed}.wav'
            if os.path.exists(p) or os.path.exists(f'{REF}/{who}.flac'): continue
            mx.random.seed(seed); sf.write(p, np.concatenate([np.array(x.audio, dtype=np.float32) for x in m.generate_voice_design(text=line, instruct=desc, language='english')]), SR); print(p)
    print('Listen, then rename the take you like to voices/<who>.flac')

def record(only=None, tries=5, batch=12, again=False):
    import mlx.core as mx, mlx_whisper
    from mlx_audio.tts.utils import load_model
    os.makedirs(RAW, exist_ok=True); L = json.load(open(f'{HERE}/lines.json')); m = load_model(CLONE); S = f'{RAW}/scores.json'; scores = json.load(open(S)) if os.path.exists(S) else {}; t0 = time.time(); done = 0
    for who, (_, line) in CAST.items():
        if only and who not in only: continue
        ref = f'{REF}/{who}.flac'; f0 = pitch(sf.read(ref, dtype='float32')[0]); todo = [l for l in L if l['who'] == who and (scores.get(key(who, l['text']), [0])[0] < .93 if again else key(who, l['text']) not in scores)]; todo.sort(key=lambda l: len(l['text']))
        for go in range(tries):
            left = []
            for i in range(0, len(todo), batch):
                part = todo[i:i + batch]; said = [say(l['text']) for l in part]; mx.random.seed(1000 * go + i); takes = {}
                try:
                    for r in m.batch_generate(texts=said, ref_audio=ref, ref_text=line, lang_code='english', temperature=[.8, .9, .7, .95, .6][go % 5], max_tokens=int(max(map(len, said)) * 1.6 + 60)): takes.setdefault(r.sequence_idx, []).append(np.array(r.audio, dtype=np.float32).reshape(-1))
                except Exception as e: print('batch failed', repr(e)[:200], flush=True); left += part; continue
                for n, l in enumerate(part):
                    if n not in takes: left.append(l); continue
                    a = trim(np.concatenate(takes[n])); d = len(a) / SR; k = key(who, l['text']); heard = mlx_whisper.transcribe(np.interp(np.arange(0, d, 1 / 16000), np.arange(len(a)) / SR, a).astype(np.float32), path_or_hf_repo=EAR, language='en', temperature=0.0, condition_on_previous_text=False)['text']
                    s = alike(said[n], heard); cps = len(said[n]) / max(d, .1); p = pitch(a); q = s
                    if d > 2 and not 7 < cps < 26: q -= .15
                    if len(said[n]) < 14 and d > 3.2: q -= .3
                    if p and not .62 < p / f0 < 1.6: q -= .1
                    if q > scores.get(k, [0])[0]: scores[k] = [round(q, 3), who, l['text'], heard.strip(), round(d, 2)]; sf.write(f'{RAW}/{k}.wav', a, SR)
                    if scores.get(k, [0])[0] < .93: left.append(l)
                done += len(part); json.dump(scores, open(S, 'w'), indent=0, ensure_ascii=False)
            print(f'{who} pass {go}: {len(todo)} lines, {len(left)} to redo, {time.time() - t0:.0f}s', flush=True); todo = left
            if not todo: break

EQ = {True: 'highpass=f=420,lowpass=f=3200,equalizer=f=1700:t=q:w=1.1:g=5,acrusher=level_in=1.6:level_out=.9:bits=10:mode=log:aa=1:mix=.35,', False: 'highpass=f=70,'}
def master():
    """Even loudness, the headset sound for whoever is on the radio, and small files."""
    from concurrent.futures import ThreadPoolExecutor
    os.makedirs(OUT, exist_ok=True); L = json.load(open(f'{HERE}/lines.json')); want = {key(l['who'], l['text']): l for l in L}
    for f in os.listdir(OUT):
        if f.split('.')[0] not in want: os.remove(os.path.join(OUT, f))
    def one(k):
        src, dst = f'{RAW}/{k}.wav', f'{OUT}/{k}.mp3'
        if not os.path.exists(src): return print('missing', want[k]['who'], want[k]['text'])
        if os.path.exists(dst) and os.path.getmtime(dst) > os.path.getmtime(src): return
        a = sf.read(src, dtype='float32')[0]; r = np.abs(a); lvl = np.sqrt((a[r > r.max() * .08] ** 2).mean()) + 1e-6; g = min(.135 / lvl, 6)
        subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', src, '-af', f"volume={g:.3f}:precision=float,{EQ[want[k]['radio'] or want[k]['who'] == 'radio']}alimiter=limit=.89:attack=2:release=60:level=0", '-ac', '1', '-ar', str(SR), '-c:a', 'libmp3lame', '-b:a', '56k', '-map_metadata', '-1', dst], check=True)
    with ThreadPoolExecutor(8) as ex: list(ex.map(one, want))
    open(os.path.join(OUT, '../voices.txt'), 'w').write('\n'.join(sorted(f[:-4] for f in os.listdir(OUT) if f.endswith('.mp3'))) + '\n')
    fs = [os.path.join(OUT, f) for f in os.listdir(OUT) if f.endswith('.mp3')]; print(len(fs), 'clips', round(sum(map(os.path.getsize, fs)) / 1e6, 1), 'MB')

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['cast']: cast()
    elif a[:1] == ['master']: master()
    else: record([x for x in a if x != 'again'] or None, again='again' in a); master()
