#!/usr/bin/env python3
"""Finds everything anybody says in the C# source and writes audio/lines.json: one entry per thing to record."""
import re, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, '../game/Assets/Scripts')
WHO = 'joe|darlene|tater|rhonda|dub|gary|chad|pickle|cowboy|lady|suit|kid|santa|radio'
FOLK = ['cowboy', 'lady', 'suit', 'kid']
FILES = ['Story.cs', 'Jobs.cs', 'Job.cs', 'Game.cs', 'Player.cs', 'Traffic.cs', 'Hud.cs', 'Menu.cs', 'Training.cs']

def literals(s):
    """(start, end, interpolated, value) of every string literal, nested ones inside $\"{...}\" included."""
    out = []; i = 0; n = len(s)
    def string(i, interp):
        st = i; j = i + 1; b = ''
        while True:
            c = s[j]
            if c == '\\': b += {'n': '\n', 't': '\t'}.get(s[j+1], s[j+1]); j += 2; continue
            if interp and s[j:j+2] == '{{': b += '{'; j += 2; continue
            if interp and c == '{':
                k = j + 1; d = 1
                while d:
                    if s[k] == '"': k = string(k, s[k-1] == '$'); continue
                    if s[k] == '{': d += 1
                    if s[k] == '}': d -= 1
                    k += 1
                b += '\x01' + s[j+1:k-1] + '\x02'; j = k; continue
            if c == '"': out.append((st, j + 1, interp, b)); return j + 1
            b += c; j += 1
    while i < n:
        if s[i:i+2] == '//': i = s.find('\n', i); i = n if i < 0 else i
        elif s[i] == "'": i += 4 if s[i+1] == '\\' else 3
        elif s[i] == '"': i = string(i, s[i-1] == '$')
        else: i += 1
    return sorted(out)

lines = {}; radio = set()                                      # (who, text) -> where
def spoken(t): return re.sub(r'\s+', ' ', re.sub(r'\*[^*]*\*|\([^)]*\)', ' ', t)).strip()
PHONE = re.compile(r'over radio|anonymous caller|from somewhere')
def add(who, text, where, call=False):
    """call: this is coming out of Joe's headset, not somebody's face."""
    if text.rstrip().endswith('('): return
    for part in text.split('|'):
        part = part.strip()
        if '\x01' in part: missed.append((where, who, text)); return
        if not re.search(r'\w', spoken(part)): continue
        far = who != 'joe' and (call or PHONE.search(text) is not None or who == 'darlene' and not re.search(r'Game.cs:3\d$|Story.cs:1(06|16)$', where))
        k = (who, spoken(part)); lines.setdefault(k, where)
        if far: radio.add(k)
missed = []; loose = []

def array(s, lits, pos):
    """All literals inside the new[] { ... } that opens at or after pos."""
    a = s.index('{', pos); d = 0; k = a; inside = {l[0]: l[1] for l in lits}
    while True:
        if k in inside: k = inside[k]; continue
        if s[k] == '{': d += 1
        if s[k] == '}':
            d -= 1
            if d == 0: break
        k += 1
    return [l for l in lits if a < l[0] < k]

def folk(w): return FOLK if w in ('{who}', 'who', 'p.id', 'id', '{id}') or w not in WHO.split('|') else [w]
used = set()
for f in FILES:
    s = open(os.path.join(SRC, f)).read(); L = literals(s)
    seen = set()
    for a, b, ip, v in L:
        who1 = re.match(r'^(%s): ' % WHO, v); st = s.rfind(' S("', 0, a) if f == 'Story.cs' else -1; call = bool(who1) and (st >= 0 and st not in seen and '=>' not in s[st:a] or re.search(r'call = \$?$', s[max(0, a-8):a]) is not None)
        if who1 and st >= 0: seen.add(st)
        for ln in v.split('\n'):
            m = re.match(r'^\s*(%s|\x01who\x02|\x01id\x02): ?(.*)$' % WHO, ln, re.S)
            if m and m[2].strip():
                for w in folk(m[1].replace('\x01', '{').replace('\x02', '}')): add(w, m[2], f'{f}:{s.count(chr(10), 0, a) + 1}', call)
                used.add(a)
    for m in re.finditer(r'new\[\] \{ ?\$?"', s):
        pre = s[max(0, m.start() - 170):m.start()]; at = f'{f}:{s.count(chr(10), 0, m.start()) + 1}'; q = None
        t = re.search(r'(?:"|\\n|\$")(%s|\{who\}|\{id\}): ?"? ?\+? ?\{? ?(?:\([^()]*\? "[^"]*" : )?(?:shout \?\? )?(?:chat \?\? )?(?:(?:U\.Pick|Jobs\.Fresh|Fresh)\((?:"\w+", )?)?$' % WHO, pre) or re.search(r'Bark\((?:"(%s)"|who|p\.id), (?:U\.Pick|Jobs\.Fresh|Fresh)\((?:"\w+", )?$' % WHO, pre) or re.search(r'\bN\("(\w+)", [^"]*$', pre) or re.search(r'(?<![\w.])(id|who) \+ ": " \+ (?:U\.Pick|Jobs\.Fresh|Fresh)\((?:"\w+", )?$', pre)
        if t:
            for w in folk(t[1] or 'who'):
                for l in array(s, L, m.start()): add(w, l[3], at); used.add(l[0])
        else: loose.append((at, [l[3][:70] for l in array(s, L, m.start())][:4], pre[-60:]))
if __name__ == '__main__':
    import sys
    from extra import more
    more(add, lambda f: open(os.path.join(SRC, f)).read(), literals, array)
    json.dump([{'who': w, 'text': t, 'at': a, 'radio': (w, t) in radio} for (w, t), a in sorted(lines.items())], open(os.path.join(HERE, 'lines.json'), 'w'), indent=0, ensure_ascii=False)
    print(len(lines), 'lines', sum(len(t) for _, t in lines), 'characters')
    from collections import Counter; print(Counter(w for w, _ in lines))
    if '-v' in sys.argv:
        for x in loose: print('LOOSE', *x, sep=' | ')
        for x in missed: print('MISSED', *[str(y).replace('\x01', '{').replace('\x02', '}') for y in x], sep=' | ')
