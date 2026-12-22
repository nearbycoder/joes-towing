"""Lines the scanner cannot work out for itself: arrays that several people share, and sentences with a blank in them."""
import re
FOLK = ['cowboy', 'lady', 'suit', 'kid']
def more(add, src, literals, array):
    j = src('Jobs.cs'); g = src('Game.cs'); v = src('Vehicle.cs'); J = literals(j); G = literals(g)
    for f in ('Story.cs', 'Game.cs', 'Jobs.cs'):                      # answers the player picks
        s = src(f); L = literals(s)
        for m in re.finditer(r'Talk\.Choose\((?=")', s):
            p = m.end()
            for l in L:
                if l[0] == p: add('joe', l[3].split('  (')[0], f'{f}:{s.count(chr(10), 0, p) + 1}'); p = l[1] + (2 if s[l[1]:l[1]+2] == ', ' else 0)
    line = lambda s, p: s.count('\n', 0, p) + 1
    def grab(s, L, anchor, who, f):
        p = s.index(anchor); b = s.rindex('{', 0, p)
        for l in array(s, L, b): 
            for w in who: add(w, l[3], f'{f}:{line(s, p)}')
        return [l[3] for l in array(s, L, b)]
    folk = lambda a: grab(j, J, a, FOLK, 'Jobs.cs')
    k = j.index('Fresh("cargo", new[] {')
    for m in re.finditer(r'\("[^"]+", "([^"]+)"\)', j[k:j.index('});', k)]): add('darlene', m[1], 'Jobs.cs cargo', True)
    grab(j, J, '"There\'s a catfish in the glovebox.', ['chad', 'gary'], 'Jobs.cs')
    for a in ["It's perfect. You're an artist.", "It's... mostly there.", "It's soup. You made", "It's a convertible now!", '...I liked the bus anyway!']:
        t = next(l[3] for l in J if l[3].startswith(a))
        for w in FOLK: add(w, t, 'Jobs.cs endings')
    folk('"It just stopped. Like my first'); folk('"The GPS said \'turn right\''); folk('"Everyone says \'Arkansas River\''); folk('"You\'re a wizard!'); folk('"HEY! HEY!! That\'s my CAR!')
    grab(j, J, '"Yep. That\'ll do it."', ['joe'], 'Jobs.cs'); grab(j, J, '"They sound upset.', ['darlene'], 'Jobs.cs'); add('darlene', "And Chad's scanner is on, so move your buns.", 'Jobs.cs')
    for m in re.finditer(r'new\[\] \{ "', j[j.index('Chats = {'):j.index('public static IEnumerator SmallTalk')]):
        c = [l[3] for l in array(j, J, j.index('Chats = {') + m.start())]
        for w in FOLK: add(w, c[0], 'Jobs.cs chats')
        for x in c[1:]: add('joe', x, 'Jobs.cs chats')
    for a in ['"I left the lights on.', '"I ran over a nail.', '"I locked my keys in the car.', '"The light\'s been on since']: folk(a)
    for a in ['Dead battery. Bring', 'Flat tire. Spare', 'Locked out. The keys', 'Out of gas. Four']: add('darlene', next(l[3] for l in J if l[3].startswith(a)), 'Jobs.cs side')
    add('darlene', 'Quick one.', 'Jobs.cs side'); add('darlene', 'Bring the Retriever.', 'Jobs.cs crane'); add('darlene', 'Repo job.', 'Jobs.cs repo')
    up = j[j.index(')[] Up = {'):]; up = up[:up.index('};')]
    for l in literals(up):
        if l[3].startswith(('Boat', 'Tiny car')): add('darlene', l[3], 'Jobs.cs crane')
    for x in grab(j, J, '"Fourteen payments behind.', [], 'Jobs.cs'): add('darlene', x, 'Jobs.cs repo')
    for x in grab(j, J, '"a six-tier wedding cake"', [], 'Jobs.cs') + ['a six-tier lemon buttercream with two tiny hand-made towing-company-accurate figurines']:
        add('darlene', f"This one's delicate. There's {x} on board.", 'Jobs.cs fragile'); add('darlene', f'So drive like there\'s {x} on board.', 'Jobs.cs fragile')
        for w in FOLK: add(w, f"It's {x}. If anything happens to it I will simply lie down in this road.", 'Jobs.cs fragile')
    for x in grab(j, J, '"Honest-ish Abe\'s Autos"', [], 'Jobs.cs'): add('darlene', f'Auction run for {x}!', 'Jobs.cs haul')
    add('darlene', "Three winners. And I use the word 'winners' like the auction does.", 'Jobs.cs haul')
    lots = array(j, J, j.index('Lots = {'))
    for x in [f'Outside {l[3]}.' for l in lots] + ['On the highway shoulder.', 'In the road.']: add('darlene', x, 'Jobs.cs tow')
    names = dict(re.findall(r'\["(\w+)"\] = "([^"]+)"', v[v.index('> Say = new()'):].split('};')[0]))
    for k, n in names.items():
        if k not in ('boat', 'tractor', 'monster', 'minivan'): add('darlene', f'Got {n} down.', 'Jobs.cs tow')
    ids = lambda a: [l[3] for l in array(j, J, j.rindex('new[]', 0, j.index(a)))]
    p = j.index('static Job Ditch('); q = j.index('string who', p)
    for k in sorted({l[3] for l in J if p < l[0] < q}): add('darlene', f"Somebody put {names[k]} down the embankment. I didn't ask how. I asked 'why', and they hung up.", 'Jobs.cs ditch')
    p = j.index('static Job River('); q = j.index('string who', p)
    for k in sorted({l[3] for l in J if p < l[0] < q}): add('darlene', f"So there's {names[k]} in the river. There's also a man on the bank asking if fish can drive.", 'Jobs.cs river')
    grab(g, G, '"HEY! I just got this out', FOLK, 'Game.cs')
    for l in array(g, G, g.index('Ads = {')): add('radio', l[3], 'Game.cs ads')
    add('darlene', "Your phone's got the job board. There's always somebody crying somewhere.", 'Story.cs first')
