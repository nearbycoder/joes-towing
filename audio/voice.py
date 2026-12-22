#!/usr/bin/env python3
"""Records every line in lines.json with Qwen3-TTS (Apache 2.0) on a Mac, checks each take with Whisper, and re-records the bad ones.

    python lines.py                 # find the lines
    python voice.py cast            # once: audition the voices described in cast.py -> voices/<who>.flac
    python voice.py again           # have another go at every line the checker did not like
    python voice.py master          # only make the mp3 files again: pauses, loudness, headset sound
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

SAY = [(r'P\.E\.T\.S\.?', 'Pets'), (r'\bPETS\b', 'Pets'), (r'\bBA\b', 'B.A.'), (r'I-44', 'I forty-four'), (r'\b2094\b', 'twenty ninety-four'), (r'\b2097\b', 'twenty ninety-seven'), (r'99%', 'ninety-nine percent'), (r'41%', 'forty-one percent'), (r'\b11th\b', 'Eleventh'), (r'\b21st\b', 'Twenty-first'), (r'--', ','), (r'~', ''), (r"(?<![A-Za-z])'([^']+?)'(?![A-Za-z])", r'\1'), (r'^\.\.\.\s*', ''), (r'\.\.\.', '... '), (r'&', 'and'), (r'wellll-come', 'welcome'), (r'\bMuskoge+\b', 'Muskogee'), (r'([A-Za-z])\1{2,}', r'\1'), (r"\bEvenin'", 'Evening'), (r"\bthat'd\b", 'that would')]
LETTERS = {'GPS', 'SUV', 'RV', 'BA', 'TV', 'AC', 'OK', 'ID', 'DJ', 'I'}
def say(t):
    """What the model is asked to say. Words in capitals come out spelled or mangled ("O.K.-lahoma"), so they are written normally."""
    for a, b in SAY: t = re.sub(a, b, t)
    t = re.sub(r"\b[A-Z][A-Z']*[A-Z]\b", lambda m: m[0] if m[0] in LETTERS or t[m.end():m.end() + 1] == '.' and len(m[0]) < 2 else m[0].capitalize() if m.start() == 0 or re.search(r'(?<!\b[A-Z])[.!?]\s+$', t[:m.start()]) else m[0].lower(), t)
    t = re.sub(r'\s+', ' ', t).strip(); return t if t[-1:] in '.!?' else t.rstrip(',') + '.'

NUM = {'0':'zero','1':'one','2':'two','3':'three','4':'four','5':'five','6':'six','7':'seven','8':'eight','9':'nine','10':'ten','11th':'eleventh','21st':'twentyfirst','okay':'ok','gonna':'goingto','alright':'allright','hmm':'hm'}
def norm(s): return ''.join(NUM.get(w, w) for w in words(s))
NUMBERS = re.compile(r'\b(hundred|thousand|ninety|eighty|seventy|sixty|fifty|forty|thirty|twenty|fourteen|eleven|eleventh|percent)\b|\d', re.I)
def alike(a, b):
    """How much of the line made it. Whisper writes numbers as digits, so those words do not count."""
    if NUMBERS.search(a) or NUMBERS.search(b): a, b = (re.sub(r'\b(one|two|three|four|five|six|seven|eight|nine|ten|and|dollars?|bucks)\b|[$%]', ' ', NUMBERS.sub(' ', re.sub(r'\d[\d,.]*\w*', ' ', x.replace('-', ' ')))) for x in (a, b))
    return difflib.SequenceMatcher(None, norm(a), norm(b), autojunk=False).ratio()

# Two spellings of the same sound. Anything else that differs is a word the model got wrong.
ALIKE = [('okay', 'ok'), ('alright', 'all right'), ('gonna', 'going to'), ('gotta', 'got a'), ('em', 'them'), ('him', 'them'), ('hmm', 'hm'), ('hun', 'hon'), ('mister', 'mr'), ('bye', 'by'), ('toe', 'tow'), ('tears', 'tiers'), ('slay', 'sleigh'), ('ive', 'i have'), ('this will', 'thisll'), ('where is', 'wheres'), ('could have', 'couldve'), ('ya', 'you'), ('kars', 'cars'), ('quick ?trek', 'kwiktrek'), ('whataburger', 'whaddaburger'), ('sepulpa', 'sapulpa'), ('mayer', 'mire'), ('muscogee', 'muskogee'), ('vanderhoek', 'vanderhook')]
def words(s):
    s = re.sub(r"in'(?=\W|$)", 'ing', s.lower().replace('\u2019', "'")); s = ' '.join(re.sub(r'[^a-z0-9 ]', ' ', s.replace("'", '')).split())
    for a, b in ALIKE: s = re.sub(rf'\b{a}\b', b, s)
    return s.split()
def wrong(text, heard):
    """The words that came out as other words: "laughing" as "lacking", "alive" as "a live". One letter in a long line is still a different joke."""
    A, B = words(text), words(heard); o = []
    for t, i, j, k, l in difflib.SequenceMatcher(None, A, B, autojunk=False).get_opcodes():
        x, y = ' '.join(A[i:j]), ' '.join(B[k:l])
        if t == 'equal' or NUMBERS.search(x) or NUMBERS.search(y) or x.replace(' ', '') == y.replace(' ', '') and y not in ('a live', 'b y', 'hooker'): continue
        o.append((x, y))
    return o

HIGH = float(os.environ.get('HIGH', 1.35))   # how far above the character's usual pitch a line may sit
def trim(a):
    """Cut the silence off both ends."""
    w = int(.01 * SR); n = len(a) // w; r = np.sqrt((a[:n*w].reshape(n, w) ** 2).mean(1) + 1e-12); on = np.where(r > max(.004, r.max() * .02))[0]
    if len(on) == 0: return a
    a = a[max(0, (on[0] - 4) * w):min(len(a), (on[-1] + 14) * w)].copy(); f = min(len(a) // 4, int(.012 * SR)); a[:f] *= np.linspace(0, 1, f); a[-f:] *= np.linspace(1, 0, f)
    return a
def cutoff(a):
    """How loud it still is right at the end: a word that was allowed to finish dies away first."""
    w = int(.01 * SR); n = len(a) // w; r = np.sqrt((a[:n*w].reshape(n, w) ** 2).mean(1)); return float(r[-9:-3].mean() / (r.max() + 1e-9)) if n > 12 else 1

def chopped(a):
    """The voice sometimes stops dead before the last letter has died away."""
    nz = np.where(np.abs(a) > 1e-4)[0]; e = nz[-1] + 1 if len(nz) else 0; w = int(.01 * SR)
    return e > 4 * w and np.sqrt((a[e-3*w:e-w] ** 2).mean()) > .024 * np.abs(a).max()

def pitch(a):
    n = int(.04 * SR); o = []
    for i in range(0, len(a) - n, n // 2):
        x = a[i:i+n] * np.hanning(n)
        if np.sqrt((x ** 2).mean()) < .012: continue
        r = np.fft.irfft(np.abs(np.fft.rfft(x, 4 * n)) ** 2)[:n]; lo, hi = SR // 420, SR // 60; k = lo + int(np.argmax(r[lo:hi]))
        if r[k] > .45 * r[0]: o.append(SR / k)
    return float(np.median(o)) if len(o) > 3 else 0

def rises(a):
    """Does the voice go up at the end, like a question?"""
    n = int(.045 * SR); f = []
    for i in range(0, len(a) - n, int(.01 * SR)):
        x = a[i:i+n] * np.hanning(n); r = np.fft.irfft(np.abs(np.fft.rfft(x, 4 * n)) ** 2)[:n]; lo, hi = SR // 450, SR // 60; k = lo + int(np.argmax(r[lo:hi]))
        if np.sqrt((x ** 2).mean()) > .008 and r[k] > .5 * r[0]: f.append(SR / k)
    if len(f) < 25: return False
    s = 12 * np.log2(np.array(f) / np.median(f)); s = np.where(s > 9, s - 12, np.where(s < -9, s + 12, s)); s = np.array([np.median(s[max(0, i-2):i+3]) for i in range(len(s))]); e = np.median(s[-9:]); return bool(e > 1.5 and e - np.percentile(s[-55:-9], 30) > 3)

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

def hear(a, words=False):
    import mlx_whisper
    r = mlx_whisper.transcribe(np.interp(np.arange(0, len(a) / SR, 1 / 16000), np.arange(len(a)) / SR, a).astype(np.float32), path_or_hf_repo=EAR, language='en', temperature=0.0, condition_on_previous_text=False, word_timestamps=words)
    return [(w['word'].strip(), float(w['start']), float(w['end'])) for g in r['segments'] for w in g['words']] if words else r['text'].strip()

# ---- room to breathe. The model runs one sentence straight into the next; people do not.
ABBR = re.compile(r'\b(Mr|Mrs|Ms|Dr|St|vs|[A-HJ-Z]|P\.E\.T\.S|B\.A)\.$')
def sentences(t):
    """[(sentence, how long to be quiet after it)]"""
    out = []; p = 0
    for m in re.finditer(r'(\.\.\.|[.!?]+)["\']?\s+', t):
        if not ABBR.search(t[:m.end(1)]): out.append((t[p:m.end()].strip(), .6 if m[1] == '...' else .46)); p = m.end()
    out.append((t[p:].strip(), 0)); return [x for x in out if re.search(r'\w', x[0])]
flat = lambda x: re.sub(r'[^a-z0-9]', '', x.lower())
def quiet(a):
    """Every stretch of real silence: (start, end) in seconds."""
    W = int(.005 * SR); n = len(a) // W; e = np.sqrt((a[:n * W].reshape(n, W) ** 2).mean(1) + 1e-12); q = e < max(.004, np.percentile(e, 90) * .07); o = []; i = 0
    while i < n:
        if q[i]:
            j = i
            while j < n and q[j]: j += 1
            o.append((i * .005, j * .005)); i = j
        i += 1
    return [x for x in o if x[1] - x[0] >= .05 and x[0] > .08 and x[1] < len(a) / SR - .08]
def same(got, want, end):
    """Is the word right at the cut the word that should be there, whole?"""
    g, w = got.lower().replace('-', ' ').split(), want.lower().replace('-', ' ').split()
    if not g or not w: return False
    x, y = (flat(g[-1]), flat(w[-1])) if end else (flat(g[0]), flat(w[0])); return x == y or NUM.get(x, x) == NUM.get(y, y) or len(y) > 4 and difflib.SequenceMatcher(None, x, y).ratio() > .84 and (x[-1:] == y[-1:] if end else x[:1] == y[:1]) or bool(NUMBERS.search(x) or NUMBERS.search(y))
def splits(a, text):
    """Where to put the pauses: [(start, end, wanted)] or None if any sentence runs into the next. A place only counts when what
    is left of it and what is right of it are each heard as the right words, so a pause can never land inside a word."""
    S = sentences(text)
    if len(S) < 2: return []
    W = hear(a, True); Q = quiet(a); out = []; A = flat(text); B = ''; at = []; p = 0; n = 0
    for i, w in enumerate(W): f = flat(w[0]); B += f; at += [i] * len(f)
    M = difflib.SequenceMatcher(None, A, B, autojunk=False).get_matching_blocks()
    for i, (t, gap) in enumerate(S[:-1]):
        n += len(flat(t)); hit = next((b.b + n - 1 - b.a for b in M if b.a <= n - 1 < b.a + b.size), None); guess = W[at[hit]][2] if hit is not None and hit < len(at) else p + (len(a) / SR - p) * len(t) / sum(len(x[0]) for x in S[i:])
        C = sorted((q for q in Q if q[0] > p + .1 and abs((q[0] + q[1]) / 2 - guess) < .75), key=lambda q: abs((q[0] + q[1]) / 2 - guess) - 2.5 * min(q[1] - q[0], .4)); ok = None
        for q in C[:4]:
            m = (q[0] + q[1]) / 2; l = hear(np.pad(a[int(p * SR):int(m * SR)], (2400, 4800)))
            if not same(l, t, True) or alike(t, l) < .7: continue
            r = hear(np.pad(a[int(m * SR):], (2400, 4800)))
            if same(r, S[i + 1][0], False): ok = q; break
        if not ok or ok[1] - ok[0] < .1: return None
        out.append((ok[0], ok[1], gap)); p = (ok[0] + ok[1]) / 2
    return out
def breathe(a, spots):
    """Make every pause at least as long as it should be, by adding silence in the middle of the silence that is there."""
    out = []; p = 0
    for x, y, want in spots:
        add = want - (y - x)
        if add < .03: continue
        m = int((x + y) / 2 * SR); out += [a[p:m], np.zeros(int(add * SR), np.float32)]; p = m
    return np.concatenate(out + [a[p:]])

def judge(a, text, f0):
    """(score, what was heard, pauses). One is perfect; below .93 it gets recorded again."""
    d = len(a) / SR; heard = hear(a); q = alike(text, heard); cps = len(text) / max(d, .1); p = pitch(a); sp = splits(a, text) if q > .8 else None
    if d > 2 and not 7 < cps < 26: q -= .15
    if len(text) < 14 and d > 3.2: q -= .3
    if p and not .66 < p / f0 < 1.5: q -= .1
    if cutoff(a) > .035 or chopped(a): q -= .09
    if sp is None: q -= .12
    q -= .08 * min(2, len(wrong(text, heard)))
    if text.rstrip()[-1:] != '?' and rises(a): q -= .08
    return round(q, 3), heard, sp
def record(only=None, tries=5, batch=12, again=False):
    import mlx.core as mx
    from mlx_audio.tts.utils import load_model
    os.makedirs(RAW, exist_ok=True); L = json.load(open(f'{HERE}/lines.json')); m = load_model(CLONE); t0 = time.time()
    for who, (_, line) in CAST.items():
        if only and who not in only: continue
        S = f'{RAW}/{who}.json'; got = json.load(open(S)) if os.path.exists(S) else {}; ref = f'{REF}/{who}.flac'; f0 = pitch(sf.read(ref, dtype='float32')[0]); mine = [l for l in L if l['who'] == who]; todo = []
        def keep(k, text, a, j): got[k] = dict(q=j[0], text=text, heard=j[1], sp=j[2]); sf.write(f'{RAW}/{k}.wav', a, SR)
        def speak(texts, go, seed):
            mx.random.seed(seed + int(os.environ.get('SALT', 0))); takes = {}
            for r in m.batch_generate(texts=texts, ref_audio=ref, ref_text=line, lang_code='english', temperature=[.8, .9, .7, .95, .6][go % 5], max_tokens=int(max(map(len, texts)) * 1.6 + 60)): takes.setdefault(r.sequence_idx, []).append(np.array(r.audio, dtype=np.float32).reshape(-1))
            return [trim(np.concatenate(takes[n])) if n in takes else None for n in range(len(texts))]
        for l in mine:
            k = key(who, l['text']); t = say(l['text']); f = f'{RAW}/{k}.wav'
            if k in got and got[k]['text'] == t and os.path.exists(f) and not (again and got[k]['q'] < .93): continue
            if k not in got and os.path.exists(f): a = sf.read(f, dtype='float32')[0]; keep(k, t, a, judge(a, t, f0))
            if k in got and got[k]['text'] != t: del got[k]
            if k not in got or got[k]['q'] < .93: todo.append(l)
        todo.sort(key=lambda l: len(l['text'])); json.dump(got, open(S, 'w')); print(f'{who}: {len(mine)} lines, {len(todo)} to record, {time.time() - t0:.0f}s', flush=True)
        for go in range(tries):
            left = []
            for i in range(0, len(todo), batch):
                part = todo[i:i + batch]; said = [say(l['text']) for l in part]
                for l, t, a in zip(part, said, speak(said, go, 1000 * go + i + 7)):
                    k = key(who, l['text'])
                    if a is not None:
                        j = judge(a, t, f0)
                        if k not in got or j[0] > got[k]['q']: keep(k, t, a, j)
                    if k not in got or got[k]['q'] < .93: left.append(l)
                json.dump(got, open(S, 'w'))
            print(f'{who} pass {go}: {len(todo)} lines, {len(left)} to redo, {time.time() - t0:.0f}s', flush=True); todo = left
            if not todo: break
        # the ones that always run together: one sentence at a time, then joined
        for l in [l for l in todo if got.get(key(who, l['text']), {}).get('sp', 1) is None]:
            k = key(who, l['text']); t = say(l['text']); parts = [[x[0], x[1], None, 0] for x in sentences(t)]
            for go in range(6):
                need = [x for x in parts if x[3] < .93]
                if not need: break
                for x, a in zip(need, speak([x[0] for x in need], go, 5000 + go)):
                    if a is None: continue
                    h = hear(np.pad(a, (2400, 4800))); p = pitch(a); q = alike(x[0], h) - (.09 if cutoff(a) > .035 or chopped(a) else 0) - (.12 if p and not .75 < p / f0 < HIGH else 0) - (.3 if len(x[0]) < 14 and len(a) > 2.4 * SR else 0)
                    if q > x[3]: x[2], x[3] = a, q
            if any(x[2] is None for x in parts): continue
            o = []; sp = []; at = 0; lv = np.median([np.sqrt((x[2] ** 2).mean()) for x in parts])
            for x in parts:
                a = x[2] * np.clip(lv / (np.sqrt((x[2] ** 2).mean()) + 1e-6), .6, 1.6); o += [a, np.zeros(int(max(0, x[1] - .12) * SR), np.float32)]
            a = np.concatenate(o); q = min(x[3] for x in parts)
            if q > got[k]['q']: keep(k, t, a, (round(q, 3), 'joined: ' + hear(a), [])); print('  joined', q, t, flush=True)
        json.dump(got, open(S, 'w'))
        for k, g in got.items():
            if g['q'] < .93: print('  weak', g['q'], who, '|', g['text'], '|', g['heard'], flush=True)

EQ = {True: 'highpass=f=420,lowpass=f=3200,equalizer=f=1700:t=q:w=1.1:g=5,acrusher=level_in=1.6:level_out=.9:bits=10:mode=log:aa=1:mix=.35,', False: 'highpass=f=70,'}
# The voice model makes these two sound about thirty. A touch lower and they are in their forties, and still sound like people; more than this sounds processed.
OLDER = {w: f'asetrate={SR}*0.94,aresample={SR},atempo=1.02,' for w in ('darlene', 'lady')}
def master():
    """Even loudness, the headset sound for whoever is on the radio, and small files."""
    from concurrent.futures import ThreadPoolExecutor
    T = {k: v for w in CAST if os.path.exists(f'{RAW}/{w}.json') for k, v in json.load(open(f'{RAW}/{w}.json')).items()}; tmp = tempfile.mkdtemp(); me = os.path.getmtime(__file__); os.makedirs(OUT, exist_ok=True); L = json.load(open(f'{HERE}/lines.json')); want = {key(l['who'], l['text']): l for l in L}
    for f in os.listdir(OUT):
        if f.split('.')[0] not in want: os.remove(os.path.join(OUT, f))
    def one(k):
        src, dst = f'{RAW}/{k}.wav', f'{OUT}/{k}.mp3'
        if not os.path.exists(src): return print('missing', want[k]['who'], want[k]['text'])
        if os.path.exists(dst) and os.path.getmtime(dst) > max(me, os.path.getmtime(src)): return
        a = sf.read(src, dtype='float32')[0]
        if T.get(k, {}).get('sp'): a = breathe(a, T[k]['sp'])
        a = np.concatenate([a, np.zeros(int(.05 * SR), np.float32)]); src = f'{tmp}/{k}.wav'; sf.write(src, a, SR); r = np.abs(a); lvl = np.sqrt((a[r > r.max() * .08] ** 2).mean()) + 1e-6; g = min(.135 / lvl, 6)
        subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', src, '-af', f"volume={g:.3f}:precision=float,afade=t=in:d=0.004,{OLDER.get(want[k]['who'], '')}{EQ[want[k]['radio'] or want[k]['who'] == 'radio']}alimiter=limit=.89:attack=2:release=60:level=0", '-ac', '1', '-ar', str(SR), '-c:a', 'libmp3lame', '-b:a', '56k', '-map_metadata', '-1', dst], check=True)
    with ThreadPoolExecutor(8) as ex: list(ex.map(one, want))
    open(os.path.join(OUT, '../voices.txt'), 'w').write('\n'.join(sorted(f[:-4] for f in os.listdir(OUT) if f.endswith('.mp3'))) + '\n')
    fs = [os.path.join(OUT, f) for f in os.listdir(OUT) if f.endswith('.mp3')]; print(len(fs), 'clips', round(sum(map(os.path.getsize, fs)) / 1e6, 1), 'MB')

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['cast']: cast()
    elif a[:1] == ['master']: master()
    else: record([x for x in a if x != 'again'] or None, again='again' in a); master()
