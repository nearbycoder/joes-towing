RED = [(.55, .012, .015), (.9, .9, .9)]; COL = trucks2.COL; WIDE = (2304, 1296)
def key(side=1, el=38): light(-52*side, el, 4.4); light(145*side, 28, 4.5, n='rim')      # one hard lamp from the front, one behind for the edge
def wipe():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def put(f, x, y, yaw=0, s=1, col=None, z=0, tilt=(0, 0)): m = make(f, col); place(m, (x, y, z), yaw, s, tilt); return m
def skyline(y=260, x0=-190, n=15, seed=3):
    import random; r = random.Random(seed); x = x0; fs = [world.deco1, world.office1, world.deco2, world.tower_glass, world.deco3, world.office2, world.deco4, city.mid1]
    for i in range(n): put(fs[i % len(fs)], x, y+r.uniform(-20, 40), r.choice((0, 90)), r.uniform(.9, 1.25), [(r.uniform(.4, .8), .5, .45), (.5, .5, .5)]); x += r.uniform(22, 32)
    put(city.tower_bok, x0+n*13, y+60, 0, 1.1)
def hero(k, pose, side=1, yaw=-8, at=(.25, -2.9, 1.12), look=(0, 0, 1.24), lens=66, **o):
    someone(k, (0, 0, 0), yaw, pose, **o); key(side); camera(at, look, lens); shoot(k, FIG, 2.6); wipe()
def wide(n, side=1, ink=1.7, at=(0, -14, 1.1), look=(4, 0, 4.4), lens=34): key(side); camera(at, look, lens); shoot(n, WIDE, ink); wipe()
HIP_L = dict(armU_L=(18, -44, 0), armL_L=(-24, 88, 0)); HIP_R = dict(armU_R=(18, 44, 0), armL_R=(-24, -88, 0))
def joe():
    hero('joe', dict(HIP_L, armU_R=(-34, 14, 0), armL_R=(-118, 0, -10), head=(3, 0, -12), torso=(0, 0, -6)))
    skyline(); put(world.driller, 34, 70, -14); wide('joe_far', ink=1.0); put(TRUCKS['heavy'], 4.9, 1.5, -38, 1, RED); wide('joe_bg')
def darlene():
    hero('darlene', dict(HIP_L, armU_R=(-26, 34, 0), armL_R=(-126, 0, 12), head=(-3, 0, 14), torso=(0, 0, 8)), yaw=10)
    skyline(seed=8, y=330); wide('darlene_far', ink=1.0); put(world.shop, 6, 17, 0, 1, [(.75, .73, .66), (.55, .02, .02)]); put(TRUCKS['regret'], -9, 9, 60, 1, COL['regret']); wide('darlene_bg', look=(3, 0, 4.0))
def dub():
    hero('dub', dict(HIP_R, armU_L=(-14, -146, 0), armL_L=(-8, 12, 0), head=(-14, 0, 14), torso=(-4, 0, 4)), yaw=-2, at=(.2, -3.5, .95), look=(.10, 0, 1.36))
    skyline(seed=5, y=420); put(world.watertower, 40, 90, 10); wide('dub_far', ink=1.0)
    put(world.pumpjack, 9, 14, -60, 1.0); put(world.oiltank, 16, 26); put(TRUCKS['regret'], 2.4, 5, -30, 1, COL['regret'])
    for i in range(7): put(people.goose, 1.5+i*1.15+(i % 2)*.4, 0, 100, 1.6, z=7.4-abs(i-3)*.62, tilt=(0, 0))
    wide('dub_bg')
def tater():
    hero('tater', dict(armU_L=(-158, -34, 0), armL_L=(-30, -20, 0), armU_R=(-162, 30, 0), armL_R=(-38, 24, 0), head=(-4, 0, 6), torso=(0, 0, -5)), yaw=6, at=(.1, -3.5, 1.0), look=(0, 0, 1.36))
    skyline(seed=9, y=300); wide('tater_far', ink=1.0); put(CARS['wiener'], 6.2, 4, -62, 1, tilt=(0, 14), z=.25); put(TRUCKS['light'], 13.4, 9.5, -62, 1, COL['light']); [put(world.cone, x, y, 20, 1, None, .02, t) for x, y, t in ((1.9, -1.5, (0, 0)), (3.4, -3.4, (0, 84)), (9.6, -1, (0, 0)))]; wide('tater_bg')
def rhonda():
    hero('rhonda', dict(HIP_L, **HIP_R, head=(4, 0, 0)), side=-1, yaw=8, at=(.15, -3.0, 1.0), look=(0, 0, 1.26))
    skyline(seed=12); wide('rhonda_far', -1, ink=1.0); m = put(TRUCKS['rotator'], 6.4, 5, -128, 1, COL['rotator']); m.out['boom'].rotation_euler = (math.radians(40), 0, 0); wide('rhonda_bg', -1)
def chad():
    hero('chad', dict(HIP_L, armU_R=(-78, 14, 0), armL_R=(-16, 0, 0), head=(2, 0, 10), torso=(0, 0, 10)), yaw=-2)
    skyline(seed=21); wide('chad_far', ink=1.0); put(world.rival, 8, 26, 0, 1, [(.9, .9, .92), (.05, .5, .8)]); put(TRUCKS['rollback'], 5, 3, -42, 1, [(.95, .95, .97), (.02, .45, .75)]); put(city.tubeman, -4, 9, 0, 1.0); wide('chad_bg')
def gary():
    hero('gary', dict(armU_R=(-20, 140, 0), armL_R=(-10, 20, 0), armU_L=(6, -10, 0), head=(0, 0, -8), torso=(0, 4, -4)), yaw=-10, at=(.1, -3.2, 1.05), look=(-.02, 0, 1.28))
    skyline(seed=15); wide('gary_far', ink=1.0); put(CARS['minivan'], 5, 2, -48, 1, [(.62, .52, .38), (.9, .9, .9)], tilt=(0, 172), z=1.75); put(world.hydrant, 1.9, -1); put(world.mailbox, 8.6, 1.4, 20); put(world.diner, 14, 24, 0, 1, [(.8, .8, .8), (.6, .1, .1)]); wide('gary_bg')
def goose():
    someone('goose', (0, 0, 0), -16, dict(head=(10, 0, 58))); key(-1); camera((.10, -1.42, .26), (.03, 0, .60), 52); shoot('goose', FIG, 3.0); wipe()
    skyline(y=190, seed=30); wide('goose_far', -1, ink=1.0); put(CARS['police'], 6, 6, -40, 1, tilt=(0, 0)); someone('suit', (3.0, 0, 0), 150, dict(armU_L=(-160, -30, 0), armU_R=(-160, 30, 0), legU_L=(-50, 0, 0), legL_L=(60, 0, 0), legU_R=(30, 0, 0), legL_R=(50, 0, 0))); someone('pickle', (8.6, 2, 0), 200, dict(armU_L=(-150, -30, 0), armU_R=(-150, 30, 0), legU_R=(-50, 0, 0), legL_R=(60, 0, 0))); wide('goose_bg', -1)
def xmas():
    someone('cow', (0, 0, 0), -30, dict(head=(2, 0, 26))); key(); camera((.45, -3.7, 1.15), (-.06, -.3, 1.02), 60); shoot('xmas', FIG, 2.6); wipe()
    skyline(seed=40); wide('xmas_far', ink=1.0); put(TRUCKS['light'], 5.6, 4, -52, 1, COL['light']); put(CARS['sleigh'], 11.2, 8.4, -52, 1, [(.45, .01, .015), (.9, .7, .2)], z=.35); put(world.xmastree, -3, 16, 0, 1.3); put(world.house1, 16, 26, 0, 1, [(.5, .6, .7), (.7, .15, .1)]); wide('xmas_bg')
CARS = cars.ALL
SCENES = {f.__name__: f for f in (joe, darlene, dub, tater, rhonda, chad, gary, goose, xmas)}
