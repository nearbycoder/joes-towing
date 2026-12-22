using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// Everybody else on the road. They are all worse drivers than Joe.
    public class Traffic : MonoBehaviour
    {
        class Car { public Vehicle v; public Edge e, next; public float s, sp, lane, laneW, stuck, honk, skill, curve = -1, curveLen, wait, laneNow; public Vector3 c0, c1, c2, c3; public bool wrecked; public float life; public string why; public float ghost, calm, reply; public System.Action<float, Collision> hit; }
        public static Traffic I; readonly List<Car> cars = new(); readonly List<Person> peds = new(); readonly Dictionary<Person, (Edge e, float s, int side, int dir)> walk = new(); public bool on = true; public int max; float spawnT, pedT; public List<Bounds> keepOut = new(); Mesh disc; Material[] lamp; public readonly List<Matrix4x4>[] lampM = { new(), new(), new() }; readonly List<Light> street = new(); float lightT; public readonly HashSet<Vehicle> hits = new();
        void Awake()
        {
            I = this; max = Gfx.Cur.cars; var mb = new MB(); var w = new Mt("#ffffff"); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2 / 14, b = (i + 1) * Mathf.PI * 2 / 14; mb.Quad(Vector3.zero, new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * .14f, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * .14f, Vector3.zero, w); } disc = mb.Build("lamp");
            lamp = new Material[3]; string[] c = { "#ff2a1a", "#ffb000", "#20ff6a" }; for (int i = 0; i < 3; i++) { lamp[i] = new Material(Resources.Load<Material>("Mats/Flat")) { enableInstancing = true }; lamp[i].SetColor("_Color", U.Hex(c[i]).linear * 5); }
            int n = 14; for (int i = 0; i < n; i++) { var l = new GameObject("streetlight").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Spot; l.spotAngle = 128; l.innerSpotAngle = 60; l.range = 26; l.color = new Color(1, .78f, .50f); l.transform.rotation = Quaternion.Euler(90, 0, 0); l.enabled = false; street.Add(l); }
        }
        int lampMax = 14; public void Limit(int cars, int lamps) { max = cars; lampMax = lamps; }
        /// 0 red, 1 yellow, 2 green
        public static int Signal(Vector3 node, bool ns) { float t = Mathf.Repeat(Time.time + node.x * .021f + node.z * .013f, 24); if (!ns) t = Mathf.Repeat(t + 12, 24); return t < 9 ? 2 : t < 11 ? 1 : 0; }
        Vector3 Focus => World.I.focus;
        bool Out(Vector3 p) { foreach (var b in keepOut) if (b.Contains(p)) return true; return false; }

        void Spawn()
        {
            for (int tries = 0; tries < 14; tries++)
            {
                var e = Map.edges[Random.Range(0, Map.edges.Count)]; float s = Random.Range(2f, Mathf.Max(3, e.len - 4)); var p = Map.Along(e, s, out var d); float q = U.FlatDist(p, Focus); if (q < 95 || q > (Game.Mobile ? 200 : 290) || Out(p)) continue; var vp = CamRig.Cam ? CamRig.Cam.WorldToViewportPoint(p) : Vector3.zero; if (q < 170 && vp.z > 0 && vp.x > -.1f && vp.x < 1.1f) continue; bool clash = false; foreach (var o in Vehicle.all) if ((o.transform.position - p).sqrMagnitude < 170) { clash = true; break; } if (clash) continue;
                string id = U.Pick(Cars.Traffic); if (e.hwy && id is "golfcart" or "motorcycle") id = "sedan"; if (id == "golfcart" && Gfx.level < 2) id = "hatch"; if (!e.hwy && !Map.streets.Exists(x => x.name == e.name && x.major) && id is "semi" or "bus") id = "suv"; var def = Cars.All[id == "minivan2" ? "minivan" : id]; var v = Vehicle.Spawn(def, p, Quaternion.LookRotation(d), id == "minivan2" ? U.Hex(U.Pick(new[] { "#8f959a", "#2c4a66", "#5a2430" })) : null); v.kinematicAI = true; v.rb.isKinematic = true; v.Engine(true); v.handbrake = false; float lw = e.lanes > 1 ? 1.75f : 0;
                cars.Add(new Car { v = v, e = e, s = s, sp = e.speed * .7f, lane = Random.value < .5f ? -lw : lw, laneW = lw, skill = id == "golfcart" ? .55f : Random.Range(.82f, 1.18f) }); cars[^1].laneNow = cars[^1].lane; Seat(v); return;
            }
        }
        static readonly string[] Folks = { "cowboy", "lady", "suit", "kid", "cowboy", "lady", "suit" };
        void Seat(Vehicle v) { if (Gfx.level < 2 || !v.seat || v.def.id == "motorcycle") return; var p = Person.Spawn(U.Pick(Folks), v.seat.position, 0); v.Sit(p.transform, v.seat); p.pose = Pose.Sit; p.scripted = true; p.crowd = true; if (v.def.id != "golfcart") p.ride = v.lod; }

        void FixedUpdate() { double t0 = Bench.Now; FixedUpdate_(); Bench.Took("traffic fixed", t0); }
        void FixedUpdate_()
        {
            if (!World.I || !on) return; float dt = Time.fixedDeltaTime; for (int i = cars.Count - 1; i >= 0; i--) { var c = cars[i]; if (!c.v) { cars.RemoveAt(i); continue; } float q = U.FlatDist(c.v.transform.position, Focus); if (q > 330 || c.v.transform.position.y < -30) { Destroy(c.v.gameObject); cars.RemoveAt(i); continue; } if (!c.wrecked) Drive(c, dt); else { c.life += dt; c.v.blink = 2; c.calm = c.v.speed is < .3f and > -.3f ? c.calm + dt : 0; if (c.calm > 2.6f && Recover(c)) continue; if (c.life > 9 && c.v.Upright && c.v.speed < .5f && q > 45 && !(TowTruck.Cur && TowTruck.Cur.Has(c.v))) { Destroy(c.v.gameObject); cars.RemoveAt(i); } } }
        }
        public string Why(Vehicle v) { var c = cars.Find(x => x.v == v); return c == null ? "not traffic" : $"wrecked {c.wrecked} left {c.e.len - c.s:0} curve {c.curve:0.0} lane {c.lane:0.0} stuck {c.stuck:0} wait {c.wait:0.0} why {c.why} sig {(c.e.b.signal ? Signal(c.e.b.p, Ns(v.transform.forward)) : -1)}"; }
        static bool Ns(Vector3 d) => Mathf.Abs(d.z) > Mathf.Abs(d.x);
        void Drive(Car c, float dt)
        {
            var v = c.v; var tr = v.transform; Vector3 pos = tr.position, fwd = tr.forward; float want = c.e.speed * c.skill * (Sky.I ? Mathf.Lerp(1, .8f, Mathf.Max(Sky.I.rain, Sky.I.snow)) : 1); float left = c.e.len - c.s;
            if (c.curve < 0)
            {
                if (c.next == null) Pick(c); if (left < 30) { bool red = false; var n = c.e.b; if (n.signal) { int sg = Signal(n.p, Ns(fwd)); red = sg == 0 || sg == 1 && left > 9; } else if (n.stop && !c.e.hwy && !c.e.ramp && c.wait < 1.1f) { red = true; if (left < 3.4f + v.half.z * .4f && c.sp < .4f) c.wait += dt; } if (red) want = Mathf.Min(want, Mathf.Max(0, (left - 2 - v.half.z * .4f) * .85f)); else if (c.next != null && Vector3.Angle(fwd, Dir(c.next)) > 40) want = Mathf.Min(want, 5.5f + left * .3f); }
            } else want = Mathf.Min(want, c.curveLen > 30 ? 99 : 7);
            // slow down, move over: ambers on and parked means somebody is working
            var tow = TowTruck.Cur; if (tow && tow.v.strobe && c.curve < 0 && Mathf.Abs(tow.v.speed) < 2)
            {
                var r = Quaternion.Inverse(tr.rotation) * (tow.v.Pos - pos); float off = c.laneNow + r.x; if (r.z > -tow.v.half.z && r.z < 80 && off > -3.2f && off < 7.5f && Mathf.Abs(r.y) < 4)
                {
                    want = Mathf.Min(want, Mathf.Max(7, c.e.speed * .5f)); float to = off > 0 ? -c.laneW : c.laneW; if (c.laneW > 0 && c.lane != to && c.stuck == 0) { bool room = true; for (int i = 0; i < cars.Count; i++) { var o = cars[i]; if (o != c && o.e == c.e && Mathf.Abs(o.s - c.s) < 9 && Mathf.Abs(o.laneNow - to) < 2) { room = false; break; } } if (room) c.lane = to; }
                    if (c.laneW > 0 && c.lane == to && r.z < 26 && Game.I.playing && !Save.Flag("moveover")) { Save.Set("moveover"); Hud.Toast("They slowed down AND moved over. Somebody take a picture.", Ui.Yellow); }
                }
            }
            // look ahead for things to not hit
            var J = Dispatch.I ? Dispatch.I.cur : null; var scene = J != null && J.phase is ("load" or "drag" or "raise" or "talk") ? J.tgt ? J.tgt : J.main : null; float gap = 60; float look = 7 + c.sp * 1.6f; float w = v.half.x; Vehicle blk = null; if (c.ghost > 0) c.ghost -= dt; foreach (var o in Vehicle.all) { if (o == v || o.frozen || c.ghost > 0 && o.kinematicAI) continue; var r = o.transform.position - pos; if (r.sqrMagnitude > 3000 || Mathf.Abs(r.y) > 3.5f) continue; r = Quaternion.Inverse(tr.rotation) * (o.Pos - pos); float ext = Mathf.Abs(Vector3.Dot(o.transform.forward, fwd)) * o.half.z + Mathf.Abs(Vector3.Dot(o.transform.right, fwd)) * o.half.x, wid = Mathf.Abs(Vector3.Dot(o.transform.forward, tr.right)) * o.half.z + Mathf.Abs(Vector3.Dot(o.transform.right, tr.right)) * o.half.x; if (r.z < 0 || Mathf.Abs(r.x) > w + wid + .25f) continue; float g = r.z - ext - v.half.z; if (scene && (o == scene || TowTruck.Cur && o == TowTruck.Cur.v)) g -= 8; if (g < gap) { gap = g; blk = o; } }
            foreach (var p in Person.all) { if (p.transform.parent) continue; var r = Quaternion.Inverse(tr.rotation) * (p.transform.position - pos); if (r.z > 0 && Mathf.Abs(r.x) < w + .7f && Mathf.Abs(r.y) < 2.5f) { float g = r.z - v.half.z - .8f; if (g < gap) { gap = g; blk = null; if (g < 8 && c.honk <= 0) { c.honk = 5; Au.At("horn_small", pos, .6f, Random.Range(.8f, 1.3f)); } } } } foreach (var p in Critter.all) { var r = Quaternion.Inverse(tr.rotation) * (p.transform.position - pos); if (r.z > 0 && Mathf.Abs(r.x) < w + p.R) gap = Mathf.Min(gap, r.z - v.half.z - 1); }
            c.why = blk ? blk.def.id + " " + gap.ToString("0.0") + (blk.driven ? " JOE" : "") : "-"; if (gap < look) want = Mathf.Min(want, Mathf.Max(0, (gap - 2.2f) * .9f)); c.honk -= dt; if (c.reply > 0 && (c.reply -= dt) <= 0) Au.At(v.def.cls == 3 ? "horn_air" : "horn_small", pos, .5f, Random.Range(.75f, 1.25f)); if (c.sp < .4f && gap < 5 && !(c.e.b.signal && left < 30 && Signal(c.e.b.p, Ns(fwd)) != 2)) { c.stuck += dt; if (c.stuck > 4 && c.honk <= 0) { c.honk = Random.Range(5, 12); Au.At(v.def.cls == 3 ? "horn_air" : "horn_small", pos, .5f, Random.Range(.75f, 1.25f)); } if (c.stuck > 6 && c.curve < 0 && Mathf.Abs(c.laneNow - c.lane) < .1f) { c.lane = c.lane > 0 || c.laneW == 0 ? (c.laneW == 0 ? -3.6f : -1.75f) : 1.75f; if (c.stuck > 9 && c.laneW > 0 && !c.e.hwy && !c.e.ramp) c.lane = -5.4f; c.stuck = 3; } else if (c.curve >= 0 && c.stuck > 7 && blk && blk.kinematicAI) { c.ghost = 2.5f; c.stuck = 0; } } else { c.stuck = Mathf.Max(0, c.stuck - dt * .3f); if (c.stuck == 0 && Mathf.Abs(c.lane) > c.laneW + .1f) c.lane = c.laneW; }
            v.throttle = 0; float acc = want > c.sp ? 3.2f : 9; v.brake = want < c.sp - .6f || c.sp < .3f ? 1 : 0; c.sp = Mathf.MoveTowards(c.sp, want, acc * dt); v.speed = c.sp;
            Vector3 np, nd; if (c.curve >= 0) { c.curve += c.sp * dt; float t = Mathf.Clamp01(c.curve / c.curveLen); float u = 1 - t; np = u * u * u * c.c0 + 3 * u * u * t * c.c1 + 3 * u * t * t * c.c2 + t * t * t * c.c3; nd = 3 * u * u * (c.c1 - c.c0) + 6 * u * t * (c.c2 - c.c1) + 3 * t * t * (c.c3 - c.c2); v.steerAng = Mathf.MoveTowards(v.steerAng, Mathf.Clamp(Vector3.SignedAngle(fwd, c.c3 - pos, Vector3.up), -30, 30), 90 * dt); if (t >= 1) { c.curve = -1; c.e = c.next; c.next = null; c.s = 0; c.wait = 0; v.blink = 0; } }
            else
            {
                c.s += c.sp * dt; np = Map.Along(c.e, c.s, out nd); var side = Vector3.Cross(Vector3.up, nd).normalized; c.laneNow = Mathf.MoveTowards(c.laneNow, c.lane, dt * Mathf.Min(1.6f, .5f + c.sp * .25f)); np += side * c.laneNow; v.steerAng = Mathf.MoveTowards(v.steerAng, 0, 60 * dt);
                if (c.s >= c.e.len - .05f) { if (c.next == null) { Destroy(v.gameObject); return; } float lw = c.next.lanes > 1 ? Mathf.Sign(c.lane == 0 ? 1 : c.lane) * 1.75f : 0; var s1 = Map.Along(c.next, 0, out var d1); var r1 = Vector3.Cross(Vector3.up, d1).normalized; c.c0 = np; c.c3 = s1 + r1 * lw; float L = Vector3.Distance(c.c0, c.c3); if (L < .8f) { c.e = c.next; c.next = null; c.s = 0; } else { c.c1 = c.c0 + nd.normalized * L * .45f; c.c2 = c.c3 - d1 * L * .45f; c.curve = 0; c.curveLen = L * 1.06f; } c.lane = c.laneNow = lw; c.laneW = Mathf.Abs(lw); }
            }
            var rot = nd.sqrMagnitude > .001f ? Quaternion.LookRotation(nd) : tr.rotation; v.rb.MovePosition(np); v.rb.MoveRotation(Quaternion.RotateTowards(tr.rotation, rot, 140 * dt)); foreach (var wh in v.wheels) wh.spin += c.sp / wh.r * dt * Mathf.Rad2Deg; v.head = Sky.I && (Sky.I.night > .4f || Sky.I.rain > .3f);
            // turn into a real physics object just before Joe hits us
            var tt = TowTruck.Cur; if (tt) { Check(c, tt.v); if (tt.load) Check(c, tt.load); if (tt.trailer) Check(c, tt.trailer); }
        }
        void Check(Car c, Vehicle o) { var d = o.Pos - c.v.Pos; if (d.sqrMagnitude > 420) return; var l = Quaternion.Inverse(c.v.transform.rotation) * d; float ez = Mathf.Abs(Vector3.Dot(o.transform.forward, c.v.transform.forward)) * o.half.z + Mathf.Abs(Vector3.Dot(o.transform.right, c.v.transform.forward)) * o.half.x, ex = Mathf.Abs(Vector3.Dot(o.transform.forward, c.v.transform.right)) * o.half.z + Mathf.Abs(Vector3.Dot(o.transform.right, c.v.transform.right)) * o.half.x; if (Mathf.Abs(l.y) < o.half.y + c.v.half.y + .3f && Mathf.Abs(l.z) < ez + c.v.half.z + .35f + Mathf.Max(0, o.rb.linearVelocity.magnitude + c.sp) * .03f && Mathf.Abs(l.x) < ex + c.v.half.x + .2f) Wake(c); }
        void Wake(Car c) { if (c.wrecked) return; c.wrecked = true; var v = c.v; var vel = v.transform.forward * c.sp; v.kinematicAI = false; v.rb.isKinematic = false; v.rb.linearVelocity = vel; v.handbrake = true; v.brake = 0; v.onCrash += c.hit = (imp, col) => { var o = col.rigidbody ? col.rigidbody.GetComponent<Vehicle>() : null; if (o && (o.driven || TowTruck.Cur && (o == TowTruck.Cur.load || o == TowTruck.Cur.trailer))) Hit(v, imp); }; foreach (var w in v.wheels) w.comp = v.def.susp * .45f; }
        /// It was only a nudge: sigh, honk, find the lane again and carry on to work.
        bool Recover(Car c)
        {
            c.calm = 1.4f; var v = c.v; if (!v.Upright || v.damage > .12f || v.rb.angularVelocity.sqrMagnitude > .05f) return false; var pos = v.transform.position; var fwd = v.transform.forward;
            var tt = TowTruck.Cur; if (tt) { if (tt.Has(v)) return false; foreach (var l in tt.lines) if (l.load == v) return false; if (Close(c, tt.v) || tt.load && Close(c, tt.load) || tt.trailer && Close(c, tt.trailer)) return false; }
            if (c.curve >= 0)
            {   // half way round a corner: draw a new corner from here
                float L = Vector3.Distance(pos, c.c3); var d1 = Dir(c.next); if (L < 2 || Vector3.Angle(fwd, c.c3 - pos) > 50) return false; c.c0 = pos; c.c1 = pos + fwd * L * .45f; c.c2 = c.c3 - d1 * L * .45f; c.curve = 0; c.curveLen = L * 1.06f;
            }
            else
            {
                float s = c.s; Vector3 np = default, nd = fwd; for (int i = 0; i < 3; i++) { np = Map.Along(c.e, s, out nd); s = Mathf.Clamp(s + Vector3.Dot(pos - np, nd.normalized), 0, c.e.len - .3f); } np = Map.Along(c.e, s, out nd); float side = Vector3.Dot(pos - np, Vector3.Cross(Vector3.up, nd).normalized); if (Mathf.Abs(side) > 5 || Vector3.Angle(fwd.Flat(), nd.Flat()) > 32 || Mathf.Abs(pos.y - np.y) > 1) return false; c.s = s; c.laneNow = side; c.lane = c.laneW == 0 ? 0 : side < 0 ? -c.laneW : c.laneW;
            }
            v.onCrash -= c.hit; c.hit = null; c.wrecked = false; c.life = c.calm = c.stuck = c.sp = 0; v.kinematicAI = true; v.rb.linearVelocity = v.rb.angularVelocity = Vector3.zero; v.rb.isKinematic = true; v.handbrake = false; v.blink = 0; if (Random.value < .6f) Au.At(v.def.cls == 3 ? "horn_air" : "horn_small", pos, .5f, Random.Range(.75f, 1.25f)); return true;
        }
        bool Close(Car c, Vehicle o) { var l = Quaternion.Inverse(c.v.transform.rotation) * (o.Pos - c.v.Pos); float f = Mathf.Abs(Vector3.Dot(o.transform.forward, c.v.transform.forward)), r = Mathf.Abs(Vector3.Dot(o.transform.right, c.v.transform.forward)); return Mathf.Abs(l.z) < f * o.half.z + r * o.half.x + c.v.half.z + .7f && Mathf.Abs(l.x) < r * o.half.z + f * o.half.x + c.v.half.x + .3f; }
        void Hit(Vehicle v, float imp) { if (!hits.Add(v)) return; Game.I.OnFender(v, imp); }
        public void Bumped(Vehicle v, Collision col) { var c = cars.Find(x => x.v == v); if (c != null) { Wake(c); var o = col.rigidbody ? col.rigidbody.GetComponent<Vehicle>() : null; if (o && o.driven) Hit(v, col.impulse.magnitude / v.def.mass); } }
        static Vector3 Dir(Edge e) => (e.pts[1] - e.pts[0]).normalized;
        void Pick(Car c)
        {
            var o = c.e.b.outs; Map.Along(c.e, c.e.len, out var d); float best = -1; foreach (var e in o) { if (e.b == c.e.a) { if (o.Count == 1) c.next = e; continue; } float ang = Vector3.SignedAngle(d, Dir(e), Vector3.up); float w = Mathf.Abs(ang) < 30 ? 1.6f : 1; if (e.ramp) w *= .35f; if (c.v.def.cls >= 2 && !e.hwy && e.lanes == 1) w *= .1f; w *= Random.value; if (w > best) { best = w; c.next = e; c.v.blink = Mathf.Abs(ang) < 30 ? 0 : ang > 0 ? 1 : -1; } } if (c.next == null && o.Count > 0) c.next = o[0]; if (c.v.def.id == "sedan" && c.v.blink != 0 && Random.value < .5f) c.v.blink = 0;
        }

        void Update() { double t0 = Bench.Now; Update_(); Bench.Took("traffic", t0); }
        void Update_()
        {
            if (!World.I || !World.I.ready) return; float dt = Time.deltaTime; if (on) { if ((spawnT -= dt) < 0) { spawnT = .18f; float dens = Sky.I && (Sky.I.hour < 5.5f || Sky.I.hour > 22.5f) ? .45f : 1; if (cars.Count < max * dens) Spawn(); } Peds(dt); Scenes(dt); } Lamps(); if ((lightT -= dt) < 0) { lightT = .5f; StreetLights(); }
        }
        /// People who are just being in Tulsa: waiting for the bus, burning burgers, drinking coffee.
        readonly Dictionary<int, Person> cast = new(); float sceneT; readonly List<int> gone = new();
        void Scenes(float dt)
        {
            if ((sceneT -= dt) > 0) return; sceneT = .4f; var sp = World.I.spots; gone.Clear(); foreach (var kv in cast) if (!kv.Value || U.FlatDist(sp[kv.Key].p, Focus) > 135) { if (kv.Value) Destroy(kv.Value.gameObject); gone.Add(kv.Key); } foreach (var g in gone) cast.Remove(g);
            if (cast.Count >= Gfx.Cur.cast || Sky.I && (Sky.I.hour < 6 || Sky.I.hour > 22)) return; for (int t = 0; t < 40; t++) { int k = Random.Range(0, sp.Count); if (cast.ContainsKey(k)) continue; var s = sp[k]; float q = U.FlatDist(s.p, Focus); if (q > 115 || q < 26 || Out(s.p)) continue; var p = Person.Spawn(U.Pick(Folks), s.p, s.yaw); p.crowd = true; p.pose = s.pose; if (s.pose == Pose.Sit) { p.scripted = true; p.transform.position -= Vector3.up * .40f; } cast[k] = p; return; }
        }
        public bool Claim(Vehicle v) { bool b = World.I.Claim(v); return cars.RemoveAll(c => c.v == v) > 0 || b; }
        /// Joe leaned on the horn: whoever is in front wakes up, gets over, or honks back. People on the walk wave. Mostly.
        public void Honked(Vehicle me)
        {
            if (!me) return; Car c = null; float bd = 28; foreach (var x in cars) { if (!x.v || x.wrecked || x.v == me) continue; var r = Quaternion.Inverse(me.transform.rotation) * (x.v.Pos - me.Pos); if (r.z > 0 && r.z < bd && Mathf.Abs(r.x) < 3 && Vector3.Dot(x.v.transform.forward, me.transform.forward) > .7f) { bd = r.z; c = x; } }
            foreach (var p in peds) if (p && !p.ragdoll && p.pose is Pose.Stand or Pose.Phone && U.FlatDist(p.transform.position, me.Pos) < 22 && Random.value < .5f) { p.mood = 0; p.pose = Random.value < .7f ? Pose.Wave : Pose.Shake; }
            if (c == null) return; c.skill = 1.3f; c.wait = 2; if (Random.value < .5f) c.reply = Random.Range(.7f, 1.3f); if (c.laneW > 0 && c.curve < 0 && Mathf.Abs(c.lane) < 2) { float to = -c.lane; if (!cars.Exists(o => o != c && o.e == c.e && Mathf.Abs(o.s - c.s) < 12 && Mathf.Abs(o.laneNow - to) < 1.5f)) c.lane = to; }
        }
        /// Heads turn when a tow truck driver walks by, and nobody stays mad for more than a few seconds.
        void Notice(Person p, bool walker)
        {
            if (!p || p.ragdoll || !Player.I) return; if (p.pose is Pose.Shake or Pose.Wave && (p.mood += .5f) > 3.5f) { p.mood = 0; p.pose = Pose.Stand; } float d = U.FlatDist(p.transform.position, Player.I.Pos); p.look = d < 18 ? Player.I.body.head : null; if (walker && d < 12 && p.pose == Pose.Stand && Random.value < .05f) { p.mood = 0; p.pose = Pose.Wave; }
        }
        /// One car, exactly here. For the test driver.
        public void Stall(Vehicle v) { var c = cars.Find(x => x.v == v); if (c != null) { c.sp = 0; Wake(c); } }
        public Vehicle Send(Edge e, float s, int side, string id = "sedan") { var p = Map.Along(e, s, out var d); var v = Vehicle.Spawn(Cars.All[id], p, Quaternion.LookRotation(d), null); v.kinematicAI = true; v.rb.isKinematic = true; v.Engine(true); v.handbrake = false; float lw = e.lanes > 1 ? 1.75f : 0; cars.Add(new Car { v = v, e = e, s = s, sp = e.speed * .7f, lane = side * lw, laneNow = side * lw, laneW = lw, skill = 1 }); return v; }
        void Peds(float dt)
        {
            if ((pedT -= dt) < 0)
            {
                pedT = .5f; peds.RemoveAll(p => !p); foreach (var p in peds) Notice(p, true); foreach (var p in cast.Values) Notice(p, false); for (int i = peds.Count - 1; i >= 0; i--) if (U.FlatDist(peds[i].transform.position, Focus) > 150) { walk.Remove(peds[i]); Destroy(peds[i].gameObject); peds.RemoveAt(i); }
                if (peds.Count < Gfx.Cur.peds && !(Sky.I && Sky.I.IsNight && peds.Count > 4)) for (int t = 0; t < 12; t++) { var e = Map.edges[Random.Range(0, Map.edges.Count)]; if (e.hwy || e.ramp) continue; float s = Random.Range(4, Mathf.Max(5, e.len - 4)); var p = Map.Along(e, s, out var d); float q = U.FlatDist(p, Focus); if (q < 45 || q > 135) continue; var st = Map.streets.Find(x => x.name == e.name); if (st == null) continue; p += Vector3.Cross(Vector3.up, d) * (st.hw + 1.3f - (st.major ? 3.5f : 2.2f)); if (Mathf.Abs(Map.HwyDist(p.x, p.z)) < 26) continue; p.y = .13f; var h = Person.Spawn(Random.value < .2f ? "kid" : U.Pick(Folks), p, 0); h.crowd = true; int dir = Random.value < .5f ? 1 : -1; peds.Add(h); walk[h] = (e, s, 0, dir); var far = Map.Along(e, dir > 0 ? e.len - 3 : 3, out _) + (p - Map.Along(e, s, out _)); far.y = .13f; h.Go(far, Random.Range(1.1f, 1.7f), () => { }); h.pose = Random.value < .25f ? Pose.Phone : Pose.Stand; break; }
            }
            foreach (var p in cast.Values) if (p && !p.ragdoll) foreach (var v in Danger()) if (v && (p.transform.position - v.Pos).sqrMagnitude < 90 && v.rb.linearVelocity.magnitude > 2 && v.Contains(p.transform.position + Vector3.up, .25f)) { p.scripted = false; p.Hit(v.rb.linearVelocity); p.pose = Pose.Shake; Game.I.OnPed(p, v.rb.linearVelocity.magnitude); }
            // everybody else out there bounces, too: customers, the crew, cows
            var dv = Danger(); foreach (var p in Person.all) if (p && p.isActiveAndEnabled && !p.ragdoll && !p.transform.parent) foreach (var v in dv) if (v && (p.transform.position - v.Pos).sqrMagnitude < 90 && v.rb.linearVelocity.magnitude > 2 && v.Contains(p.transform.position + Vector3.up, .25f) && !walk.ContainsKey(p) && !cast.ContainsValue(p)) { var g = p.goal; var sd = v.transform.right * (Vector3.Dot(p.transform.position - v.Pos, v.transform.right) < 0 ? -4 : 4); p.Hit(Vector3.ClampMagnitude(v.rb.linearVelocity, 5) + sd); p.goal = g; Hud.Joke(U.Pick(Easy), Ui.Yellow); break; }
            foreach (var c in Critter.all) if (c) foreach (var v in dv) if (v && (c.transform.position - v.Pos).sqrMagnitude < 90 && v.rb.linearVelocity.magnitude > (c.id == "dog" ? 2.5f : 5) && v.Contains(c.transform.position + Vector3.up * .6f, c.id == "dog" ? 1.5f : .2f)) { if (c.id == "dog") { if (c.scare <= 0) c.Scare(v.Pos); } else { var vel = v.rb.linearVelocity; var side = Vector3.Cross(Vector3.up, vel); if (c.Fling(Vector3.ClampMagnitude(vel, 11) + side.normalized * (Vector3.Dot(side, c.transform.position - v.Pos) < 0 ? -6 : 6))) Hud.Joke(c.id == "cow" ? "Cow (airborne). She's fine. She's thrilled." : "Goose (returned to sender)", Ui.Cream); } break; }
            var tt = TowTruck.Cur; foreach (var p in peds)
            {
                if (!p || p.ragdoll) continue; foreach (var v in Danger()) { if (!v) continue; var d = p.transform.position - v.Pos; if (d.sqrMagnitude > 500) continue; float sp = v.rb.linearVelocity.magnitude; if (sp < 2) continue; if (v.Contains(p.transform.position + Vector3.up, .25f)) { p.Hit(v.rb.linearVelocity); Game.I.OnPed(p, sp); } else if (sp > 6 && Vector3.Dot(d, v.rb.linearVelocity) > 0 && Vector3.Cross(v.rb.linearVelocity / sp, d.Flat()).magnitude < v.half.x + 1.2f && d.magnitude < sp * .9f && p.pose != Pose.Panic) { p.pose = Pose.Panic; var side = Vector3.Cross(Vector3.up, v.rb.linearVelocity.normalized); p.Go(p.transform.position + side * Mathf.Sign(Vector3.Dot(side, d)) * 5, 5.5f, () => p.pose = Pose.Shake); } }
                if (p.id == "kid" && tt) { float kd = (p.transform.position - tt.v.Pos).sqrMagnitude; if (p.pose == Pose.Pump) { if (!tt.v.driven || kd > 45 * 45) p.pose = Pose.Stand; else p.Face(tt.v.Pos); } else if (!p.pumped && tt.v.driven && kd < 30 * 30 && p.pose == Pose.Stand && p.goal != null) { p.pumped = true; p.goal = null; p.pose = Pose.Pump; } }     // you know the one: fist up, pull the cord
                if (p.goal == null && !p.ragdoll && p.pose is Pose.Stand or Pose.Phone && walk.TryGetValue(p, out var w)) { walk[p] = (w.e, w.s, w.side, -w.dir); var a = Map.Along(w.e, w.dir > 0 ? 3 : w.e.len - 3, out var dd); var st = Map.streets.Find(x => x.name == w.e.name); a += Vector3.Cross(Vector3.up, dd) * (st.hw + 1.3f - (st.major ? 3.5f : 2.2f)); a.y = .13f; p.Go(a, 1.4f); }
            }
        }
        static readonly string[] Easy = { "Easy, Joe. That one might tip.", "They're fine. They're bouncy.", "You're supposed to tow the CAR." };
        readonly Vehicle[] dg = new Vehicle[4]; Vehicle[] Danger() { var t = TowTruck.Cur; dg[0] = t ? t.v : null; dg[1] = t ? t.load : null; dg[2] = t ? t.trailer : null; dg[3] = Player.I && Player.I.inCar && (!t || Player.I.inCar != t.v) ? Player.I.inCar : null; return dg; }
        void Lamps()
        {
            foreach (var l in lampM) l.Clear(); var cp = CamRig.Cam ? CamRig.Cam.transform.position : Focus; float rng = Game.Mobile ? 160 : 330; foreach (var (m, node) in World.I.lamps) { var p = (Vector3)m.GetColumn(3); if ((p - cp).sqrMagnitude > rng * rng) continue; var f = m.rotation * Vector3.forward; int sg = Signal(node, Mathf.Abs(f.z) > .5f); int j = sg; for (int k = 0; k < 2; k++) lampM[j].Add(m * Matrix4x4.TRS(new Vector3(k == 0 ? 4.2f : 7.2f, 6.55f - (sg == 0 ? 0 : sg == 1 ? .35f : .70f), .325f), Quaternion.identity, Vector3.one)); }
            for (int i = 0; i < 3; i++) if (lampM[i].Count > 0) Graphics.RenderMeshInstanced(new RenderParams(lamp[i]) { worldBounds = new Bounds(cp, Vector3.one * 2000) }, disc, 0, lampM[i], Mathf.Min(lampM[i].Count, 500));
        }
        readonly List<(float d, Vector3 p)> near = new();
        void StreetLights()
        {
            bool on = Sky.I && Sky.I.night > .35f; near.Clear(); if (on) foreach (var p in World.I.lampPts) { float d = (p - Focus).sqrMagnitude; if (d < 130 * 130) near.Add((d, p)); } near.Sort((a, b) => a.d.CompareTo(b.d));
            for (int i = 0; i < street.Count; i++) { bool e = i < near.Count && i < lampMax; street[i].enabled = e; if (e) { street[i].transform.position = near[i].p; street[i].intensity = 210 * Sky.I.night; } }
        }
        public void ClearAll() { foreach (var c in cars) if (c.v) Destroy(c.v.gameObject); cars.Clear(); foreach (var p in peds) if (p) Destroy(p.gameObject); peds.Clear(); walk.Clear(); foreach (var p in cast.Values) if (p) Destroy(p.gameObject); cast.Clear(); World.I.ResetParked(); }
    }
}
