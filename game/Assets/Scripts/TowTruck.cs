using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    public enum Rig { Lift, Deck, Trailer }

    public class TDef : VDef
    {
        public Rig rig; public long price; public int level; public float maxTow, pull; public int lines = 1; public bool boom, crane; public string blurb, tag; public string[] colors;
    }
    /// The fleet, from worst to best.
    public static class Fleet
    {
        public static readonly List<TDef> All = new();
        static void A(TDef d) { d.model = "Trucks/" + d.id; d.grip = 1.12f; d.susp = .24f; d.paints = d.colors; All.Add(d); }
        public static TDef Get(string id) => All.Find(d => d.id == id);
        static Fleet()
        {
            string[] red = { "#b01217", "#1d4fa3", "#17181b", "#e8e6df", "#2f7d43", "#e0791d", "#6a3fb0", "#e3b32a" };
            A(new TDef { id = "truck_regret", name = "The Regret", tag = "1984. Still 1984.", blurb = "Bought off a guy named Merle who was running. Two doors, both the wrong color. The boom is welded to the bed, and the bed is welded to hope.", mass = 2600, power = 82, top = 27, cls = 1, engine = "engine_small", comY = .62f, rig = Rig.Lift, price = 0, level = 1, maxTow = 2300, pull = 15, boom = true, steer = 38, colors = new[] { "#6fa8a0", "#8c5a34", "#b9a27c", "#7a7f58" } });
            A(new TDef { id = "truck_light", name = "Hook Norris", tag = "Light-duty wheel lift", blurb = "A real tow truck, with a real wheel lift and a heater that has two settings: off and Sahara.", mass = 3900, power = 175, top = 33, cls = 1, engine = "engine_truck", comY = .66f, rig = Rig.Lift, price = 3500, level = 3, maxTow = 4200, pull = 36, boom = true, steer = 37, colors = red });
            A(new TDef { id = "truck_rollback", name = "Slidin' Dirty", tag = "Rollback flatbed", blurb = "The bed slides. The bed tilts. The bed has seen things. For cars that are too fancy, too broken or too upside down to roll.", mass = 6800, power = 210, top = 31, cls = 2, engine = "engine_truck", comY = .78f, rig = Rig.Deck, price = 7500, level = 5, maxTow = 5600, pull = 42, steer = 40, colors = red });
            A(new TDef { id = "truck_medium", name = "Medium Dwayne", tag = "Medium-duty wrecker", blurb = "Box trucks, buses and bad decisions. Named after a large man who was, by his own account, a medium.", mass = 9800, power = 265, top = 31, cls = 2, engine = "engine_truck", comY = .92f, rig = Rig.Lift, price = 15000, level = 8, maxTow = 12000, pull = 80, lines = 2, boom = true, steer = 41, colors = new[] { "#d0651b", "#b01217", "#1d4fa3", "#17181b", "#2f7d43", "#e3b32a" } });
            A(new TDef { id = "truck_hauler", name = "The Long Weekend", tag = "Three-car hauler", blurb = "Sixty-two feet of paperwork. Drive the cars on, strap them down, and never, ever trust a GPS that says 'turn around'.", mass = 8600, power = 360, top = 32, cls = 3, engine = "engine_big", comY = .95f, rig = Rig.Trailer, price = 24000, level = 11, maxTow = 9000, pull = 30, steer = 44, colors = new[] { "#5f3aa6", "#b01217", "#1d4fa3", "#17181b", "#2f7d43", "#e0791d" } });
            A(new TDef { id = "truck_heavy", name = "Big Red", tag = "Heavy wrecker, unit 918", blurb = "The dream. Two winches, ten tires, and enough chrome to blind a satellite. Semis lie down on purpose just to meet her.", mass = 17500, power = 460, top = 32, cls = 3, engine = "engine_big", comY = 1.0f, rig = Rig.Lift, price = 40000, level = 14, maxTow = 40000, pull = 170, lines = 2, boom = true, steer = 43, colors = red });
            A(new TDef { id = "truck_rotator", name = "The Golden Retriever", tag = "75-ton rotator", blurb = "It spins. It lifts. It is, by every measure that matters, a very good boy.", mass = 30000, power = 540, top = 30, cls = 3, engine = "engine_big", comY = 1.1f, rig = Rig.Lift, price = 100000, level = 18, maxTow = 60000, pull = 300, lines = 2, boom = true, crane = true, steer = 45, colors = new[] { "#d99b1c", "#b01217", "#17181b", "#e8e6df", "#1d4fa3" } });
        }
        public static readonly VDef Trailer = new() { id = "trailer_hauler", model = "Trucks/trailer_hauler", name = "The Rest Of The Weekend", mass = 5200, cls = 3, trailer = true, comY = .5f, paints = new[] { "#5f3aa6" }, susp = .2f };
    }

    /// One winch cable.
    public class Line
    {
        public Transform src; public Vehicle load; public Vector3 lp; public Transform held; public float len, tension, max, over, stall, turn, side; public bool tight; public LineRenderer vis; public bool Attached => load; public Vector3 End => load ? load.transform.TransformPoint(lp) : held ? held.position : src.position; public string point;
        public float Dist => Vector3.Distance(src.position, End);
    }

    /// Everything a tow truck does that a normal truck does not.
    public class TowTruck : MonoBehaviour
    {
        public static TowTruck Cur; public Vehicle v; public TDef def; public float lift = -1, deckS, deckT, ramp = 1, boomA, turn, ext; public Vehicle load; public bool loadFront; public ConfigurableJoint joint; public readonly List<Line> lines = new(); public int sel; public readonly List<Vehicle> strapped = new(); public Vehicle trailer; public bool strapBonus; public float strain, maxG; public bool legs; public float hookT;
        Transform stinger, crossbar, hitch, deck, turntable, boom, boom2, ramps, outL, outR; readonly Dictionary<Transform, (Vector3 p, Quaternion q)> rest = new(); AudioSource hyd, win; float hydT, winT, hydV, winV; BoxCollider deckCol; Vector3 hitchTarget; float beepT, gT, solidT; public float pullMul = 1; Vehicle rolling; float rollT; ConfigurableJoint fifth; float baseMass; readonly List<GameObject> ghosts = new(); Vector3 lastV;

        public static TowTruck Spawn(TDef d, Vector3 p, float yaw, Color? c = null)
        {
            var v = Vehicle.Spawn(d, p, Quaternion.Euler(0, yaw, 0), c ?? U.Hex(d.colors[0])); var t = v.gameObject.AddComponent<TowTruck>(); t.Init(v, d); return t;
        }
        Transform Part(string n) { var t = U.Find(v.model, n); if (t) rest[t] = (transform.InverseTransformPoint(t.position), Quaternion.Inverse(transform.rotation) * t.rotation); return t; }
        void Init(Vehicle vv, TDef d)
        {
            v = vv; def = d; baseMass = d.mass; stinger = Part("stinger"); crossbar = Part("crossbar"); hitch = Part("hitch"); deck = Part("deck"); turntable = Part("turntable"); boom = Part("boom"); boom2 = Part("boom2"); outL = Part("outrigger_L"); outR = Part("outrigger_R"); hyd = Au.Loop(transform, "hydraulic", 50); win = Au.Loop(transform, "winch", 60);
            for (int i = 0; i < d.lines; i++) { var s = U.Find(v.model, i == 0 ? "winch_L" : "winch_R"); if (!s) continue; lines.Add(new Line { src = s, max = d.pull * 1000 }); }
            if (deck) { v.ground = 1 << Lay.World; deckCol = Box(deck, "deck", new Vector3(0, 1.10f, -.88f), new Vector3(2.44f, .10f, 5.6f)); }
            foreach (var p in new[] { turntable, boom, boom2 }) if (p) Solid(p); if (d.rig == Rig.Trailer) AttachTrailer(); v.onCrash += Crash;
        }
        /// The boom is made of steel: a car on the cable hits it. Buildings, people and lamp posts are let off.
        readonly List<BoxCollider> steel = new(); void Solid(Transform p)
        {
            var mf = p.GetComponent<MeshFilter>(); if (!mf) return; var me = mf.sharedMesh; if (!me || !me.isReadable) return; var vs = me.vertices; var tr = me.triangles; var b = me.bounds; int ax = b.size.x > b.size.y && b.size.x > b.size.z ? 0 : b.size.y > b.size.z ? 1 : 2; int n = p == turntable ? 1 : 4; float s = b.size[ax] / n;
            for (int k = 0; k < n; k++)
            {
                float a0 = b.min[ax] + k * s, a1 = a0 + s; Vector3 lo = Vector3.one * 1e9f, hi = -lo; void Add(Vector3 q) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                for (int i = 0; i < tr.Length; i += 3) for (int e = 0; e < 3; e++) { Vector3 A = vs[tr[i + e]], B = vs[tr[i + (e + 1) % 3]]; float x = A[ax], y = B[ax]; if (x > y) { (x, y) = (y, x); (A, B) = (B, A); } if (y < a0 || x > a1) continue; float d = y - x; if (d < 1e-5f) { Add(A); Add(B); continue; } Add(Vector3.Lerp(A, B, (a0 - x) / d)); Add(Vector3.Lerp(A, B, (a1 - x) / d)); }
                if (lo.x > hi.x) continue; var g = new GameObject("steel") { layer = Lay.Vehicle }; g.transform.SetParent(p, false); var c = g.AddComponent<BoxCollider>(); c.center = (lo + hi) / 2; c.size = hi - lo; c.excludeLayers = Vehicle.OnlyCars; c.enabled = false; steel.Add(c);
            }
        }
        BoxCollider Box(Transform parent, string n, Vector3 truckLocal, Vector3 size, Transform root = null) { root ??= transform; var g = new GameObject(n) { layer = Lay.Deck }; g.transform.SetParent(parent); g.transform.SetPositionAndRotation(root.TransformPoint(truckLocal), root.rotation); var b = g.AddComponent<BoxCollider>(); b.size = size; b.sharedMaterial = new PhysicsMaterial { dynamicFriction = .5f, staticFriction = .55f }; return b; }
        void AttachTrailer()
        {
            var fw = U.Find(v.model, "fifth"); trailer = Vehicle.Spawn(Fleet.Trailer, transform.position, transform.rotation, v.paint); var kp = U.Find(trailer.model, "kingpin"); trailer.Teleport(transform.position + transform.rotation * (transform.InverseTransformPoint(fw.position).Flat() - trailer.transform.InverseTransformPoint(kp.position).Flat()), transform.rotation);
            ramps = U.Find(trailer.model, "ramps"); rest[ramps] = (trailer.transform.InverseTransformPoint(ramps.position), Quaternion.Inverse(trailer.transform.rotation) * ramps.rotation); Box(trailer.transform, "deck", new Vector3(0, .84f, -.35f), new Vector3(2.44f, .08f, 13.95f), trailer.transform); Box(ramps, "ramp", new Vector3(0, .84f, -8.74f), new Vector3(2.1f, .07f, 2.95f), trailer.transform); trailer.handbrake = false; trailer.ground = 1 << Lay.World;
            fifth = gameObject.AddComponent<ConfigurableJoint>(); fifth.connectedBody = trailer.rb; fifth.autoConfigureConnectedAnchor = false; fifth.anchor = transform.InverseTransformPoint(fw.position); fifth.connectedAnchor = trailer.transform.InverseTransformPoint(kp.position); Lock(fifth, 88, 14, 5); trailer.liftFront = true;
        }
        static void Lock(ConfigurableJoint j, float yaw, float pitch, float roll)
        {
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.axis = Vector3.right; j.secondaryAxis = Vector3.up; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.lowAngularXLimit = new SoftJointLimit { limit = -pitch }; j.highAngularXLimit = new SoftJointLimit { limit = pitch }; j.angularYLimit = new SoftJointLimit { limit = yaw }; j.angularZLimit = new SoftJointLimit { limit = roll }; j.enablePreprocessing = false; j.enableCollision = false; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .25f; j.projectionAngle = 12;
        }
        void OnDestroy() { foreach (var l in lines) if (l.vis) Destroy(l.vis.gameObject); foreach (var s in strapped) if (s) Destroy(s.gameObject); if (trailer) Destroy(trailer.gameObject); if (Cur == this) Cur = null; }

        // ---------------------------------------------------------------- wheel lift
        public Vector3 HitchPos => hitch ? hitch.position : transform.position;
        /// Best thing to hook with the lift: any vehicle whose nose or tail is right behind us.
        public Vehicle Near(out bool front, out Vector3 delta, float range = 9)
        {
            front = true; delta = Vector3.zero; if (def.rig != Rig.Lift || load) return null; Vehicle best = null; float bd = range; var hp = HitchPos;
            foreach (var o in Vehicle.all) { if (o == v || o.kinematicAI || !o.Upright || o.transform.parent || o.GetComponent<TowTruck>()) continue; for (int i = 0; i < 2; i++) { var h = i == 0 ? o.hookF : o.hookR; if (!h) continue; var d = transform.InverseTransformVector(h.position - hp); if (d.z > 1.4f) continue; float m = new Vector2(d.x, d.z).magnitude; if (m < bd && Mathf.Abs(d.y) < 1.7f + def.cls * .3f) { bd = m; best = o; front = i == 0; delta = d; } } }
            return best;
        }
        public bool CanHook(out Vehicle o, out bool front) { o = Near(out front, out var d, 1.5f + def.cls * .12f); return o && Mathf.Abs(d.x) < .9f + def.cls * .08f && Mathf.Abs(v.speed) < 1.2f; }
        public bool Hook()
        {
            if (!CanHook(out var o, out bool front)) return false; load = o; loadFront = front; hookT = Time.time; if (lift < 0) hydT = .4f; lift = 0; o.handbrake = false; o.throttle = o.steer = 0; strapBonus = false; maxG = 0; var h = front ? o.hookF : o.hookR; joint = gameObject.AddComponent<ConfigurableJoint>(); joint.autoConfigureConnectedAnchor = false; joint.connectedBody = o.rb; joint.anchor = transform.InverseTransformPoint(h.position); var c = o.transform.InverseTransformPoint(h.position); joint.connectedAnchor = c;
            // The load sits at some yaw already: zero the joint around "straight behind us".
            var want = transform.rotation * (front ? Quaternion.identity : Quaternion.Euler(0, 180, 0)); var keep = o.transform.rotation; o.transform.rotation = want; Lock(joint, 62, 24, 9); o.transform.rotation = keep; hitchTarget = joint.anchor; Au.At("clank", h.position, .9f); Au.At("chain", h.position, .7f); Fx.Sparks(h.position, 5); hooked?.Invoke(o); return true;
        }
        public Vehicle was; public Action<Vehicle> hooked, unhooked; public Action<string> oops;
        public void Unhook(bool violent = false)
        {
            if (!load) return; var o = load; load = null; was = violent ? null : o; if (joint) Destroy(joint); o.liftFront = o.liftRear = false; o.handbrake = !violent; Au.At(violent ? "snap" : "latch", HitchPos); unhooked?.Invoke(o);
        }
        // ---------------------------------------------------------------- cables
        public Line Sel => lines.Count > 0 ? lines[Mathf.Min(sel, lines.Count - 1)] : null;
        public void Grab(Transform hand) { var l = Sel; if (l == null || l.Attached) return; l.held = hand; Au.At("chain", l.src.position, .6f); }
        public void Attach(Line l, Vehicle o, Vector3 lp, string point) { l.held = null; l.load = o; l.lp = lp; l.point = point; sel = lines.IndexOf(l); l.len = l.Dist + .3f; o.handbrake = false; if (def.rig == Rig.Deck) Ghost(o); Au.At("latch", l.End); Au.At("clank", l.End, .5f); }
        /// Cars roll onto a bed on their wheels; keep bumpers and overhangs from snagging on the edge of it.
        readonly HashSet<Vehicle> ghosted = new();
        public void Ghost(Vehicle o)
        {
            if (!o || o == v || o == trailer || !ghosted.Add(o)) return; var mine = new List<Collider>(); foreach (var c in (trailer ? trailer.transform : transform).GetComponentsInChildren<Collider>()) if (!c.GetComponentInParent<Vehicle>() || c.GetComponentInParent<Vehicle>() == (trailer ? trailer : v)) mine.Add(c); foreach (var a in o.GetComponentsInChildren<Collider>()) foreach (var b in mine) Physics.IgnoreCollision(a, b);
        }
        void Solid() { ghosted.RemoveWhere(o => { if (!o) return true; if (o.frozen || lines.Exists(l => l.load == o) || U.FlatDist(o.Pos, trailer ? trailer.Pos : v.Pos) < 11) return false; foreach (var a in o.GetComponentsInChildren<Collider>()) foreach (var b in (trailer ? trailer.transform : transform).GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, false); return true; }); }
        public void Detach(Line l) { if (l.load && !lines.Exists(x => x != l && x.load == l.load) && load != l.load && !strapped.Contains(l.load)) l.load.handbrake = true; l.load = null; l.held = null; l.tension = 0; Au.At("latch", l.src.position, .7f); }
        public string State => $"legs {legs} deck {deckS:0.0}/{deckT:0.0} strapped {strapped.Count} rolling {(bool)rolling} lines " + string.Join(";", lines.ConvertAll(l => l.Attached ? $"{l.load.def.id} dist {l.Dist:0.0} len {l.len:0.0} ten {l.tension:0} turn {l.turn:0.0} tight {l.tight} up {l.load.transform.up.y:0.0}" : "-"));
        public Line Held => lines.Find(l => l.held);
        bool Lifts(Line l) => def.crane && l.point != null && l.point.StartsWith("lifting");
        public void Winch(float dir, float dt)
        {
            if (sel < lines.Count && !lines[sel].Attached) { int i = lines.FindIndex(x => x.Attached); if (i >= 0) sel = i; }     // never reel in a hook that is hanging on the truck
            foreach (var l in lines) if (l.Attached && (sel >= lines.Count || lines[sel] == l)) { if (dir > 0 && Lifts(l) && l.len < 4.5f && Time.time - l.load.steelT < .25f) { winT = .2f; continue; } /* up against the boom: the winch gives up before the paint does */ float eff = 1 - Mathf.Clamp01((l.tension - l.max * pullMul * .9f) / (l.max * pullMul * .25f)); l.len = Mathf.Clamp(l.len - dir * dt * (dir > 0 ? l.len > l.Dist + .6f ? 4.5f : 1.15f * eff : 1.6f), .55f, 60); if (dir > 0) l.len = Mathf.Max(l.len, l.Dist - 1.2f); winT = .2f; }
        }
        // ---------------------------------------------------------------- deck
        public Vehicle OnDeck(out bool ok)
        {
            ok = false; if (def.rig == Rig.Deck) { foreach (var o in Vehicle.all) if (o != v && !o.kinematicAI && !strapped.Contains(o)) { var p = deck.InverseTransformPoint(o.Pos); var q = DeckPoint(o.Pos); if (Mathf.Abs(q.x) < 1.2f && q.y > .2f && q.y < 4 && q.z > -Mathf.Max(4.4f, o.half.z + 1.2f) && q.z < 2.4f) { ok = q.z > Mathf.Min(-2.2f, .2f - o.half.z) && Vector3.Dot(o.transform.up, deck.up) > -2; return o; } } }
            if (def.rig == Rig.Trailer) foreach (var o in Vehicle.all) if (o != v && o != trailer && !o.kinematicAI && !strapped.Contains(o)) { var q = trailer.transform.InverseTransformPoint(o.Pos); if (Mathf.Abs(q.x) < 1.4f && q.y > .8f && q.y < 4 && q.z > -7f && q.z < 6.8f) { ok = o.Upright; return o; } }
            return null;
        }
        Vector3 L0(Vehicle o) => transform.InverseTransformPoint(o.Pos);
        Vector3 DeckPoint(Vector3 w) { var r = rest[deck]; return Quaternion.Inverse(deck.rotation * Quaternion.Inverse(r.q)) * (w - deck.position) + r.p - new Vector3(0, 1.12f, 0); }
        public bool Strap()
        {
            var o = OnDeck(out bool ok); if (!o || !ok) return false; if (def.rig == Rig.Trailer) { int slot = FreeSlot(trailer.transform.InverseTransformPoint(o.Pos).z); if (slot < 0) return false; o.slot = slot; }
            o.rb.linearVelocity = o.rb.angularVelocity = Vector3.zero; o.rb.interpolation = RigidbodyInterpolation.None; o.rb.isKinematic = true; o.rb.detectCollisions = false; o.kinematicAI = false; o.frozen = true; o.Engine(false); o.transform.SetParent(def.rig == Rig.Deck ? deck : trailer.transform, true); strapped.Add(o); strapBonus = true; if (def.rig == Rig.Deck) v.rb.mass = baseMass + o.def.mass * .7f; else trailer.rb.mass = Fleet.Trailer.mass + strapped.Count * 900; Au.At("strap", o.Pos); Au.At("ratchet", o.Pos, .8f); hooked?.Invoke(o); return true;
        }
        static readonly float[] SlotZ = { 4.25f, -.3f, -4.85f };
        int FreeSlot(float z) { int b = -1; float bd = 1e9f; for (int i = 0; i < 3; i++) if (!strapped.Exists(s => s.slot == i)) { float d = Mathf.Abs(SlotZ[i] - z); if (d < bd) { bd = d; b = i; } } return b; }
        public void Unstrap(Vehicle o)
        {
            if (!strapped.Remove(o)) return; o.transform.SetParent(null, true); o.frozen = false; o.rb.isKinematic = false; o.rb.detectCollisions = true; o.rb.interpolation = RigidbodyInterpolation.Interpolate; o.rb.linearVelocity = v.rb.linearVelocity; o.handbrake = false; if (def.rig == Rig.Deck) { rolling = o; rollT = 0; } foreach (var w in o.wheels) w.comp = o.def.susp * .45f; v.rb.mass = baseMass; if (trailer) trailer.rb.mass = Fleet.Trailer.mass + strapped.Count * 900; Au.At("strap", o.Pos, .7f); unhooked?.Invoke(o);
        }
        public bool Has(Vehicle o) => o && (load == o || strapped.Contains(o));
        public bool Hauling => load || strapped.Count > 0;

        // ---------------------------------------------------------------- controls. up: raise / stow, down: lower / deploy
        public void Lever(float d, float dt)
        {
            if (d == 0) return; float a = 0; if (def.rig == Rig.Lift) { float o = lift; float w = load ? Mathf.Clamp01(1.2f - load.def.mass / def.maxTow * .7f) : 1; lift = Mathf.Clamp(lift + d * dt * (lift < 0 || lift == 0 && d < 0 ? 1.1f : .55f * Mathf.Max(.25f, w)), load ? 0 : -1, 1); if (!load && lift > 0 && d > 0) lift = Mathf.MoveTowards(lift, 1, 0); a = lift - o; }
            else if (def.rig == Rig.Deck) { if (d < 0) { if (deckS < 1) { a = 1; deckS = Mathf.MoveTowards(deckS, 1, dt * .42f); } else if (deckT < 1) { a = 1; deckT = Mathf.MoveTowards(deckT, 1, dt * .5f); } } else { if (deckT > 0) { a = 1; deckT = Mathf.MoveTowards(deckT, 0, dt * .4f); } else if (deckS > 0) { a = 1; deckS = Mathf.MoveTowards(deckS, 0, dt * .38f); } } }
            else { float o = ramp; ramp = Mathf.MoveTowards(ramp, d > 0 ? 1 : 0, dt * .6f); a = ramp - o; }
            if (a != 0) hydT = .15f;
        }
        public void Boom(float el, float yaw, float ex, float dt) { if (!boom) return; if (el != 0 || yaw != 0 && def.crane || ex != 0) hydT = .15f; boomA = Mathf.Clamp(boomA + el * dt * 12, 0, def.crane ? 58 : 34); if (def.crane) { turn = Mathf.Repeat(turn + yaw * dt * 16 + 180, 360) - 180; ext = Mathf.Clamp01(ext + ex * dt * .25f); } }
        public bool Stowed => def.rig switch { Rig.Deck => deckS < .02f, Rig.Trailer => ramp > .95f, _ => true };
        void Place(Transform t, Vector3 p, Quaternion q, Transform root) => t.SetPositionAndRotation(root.TransformPoint(p), root.rotation * q);

        void Pose()
        {
            var R = transform; if (stinger)
            {
                seen = Mathf.MoveTowards(seen, lift, Time.deltaTime * 1.4f); float a = seen < 0 ? Mathf.Lerp(-7, 78, -seen) : Mathf.Lerp(-7, 13, seen); if (def.rig != Rig.Lift) a = 78; var s = rest[stinger]; var q = Quaternion.Euler(a, 0, 0); Place(stinger, s.p, q * s.q, R); var c = rest[crossbar]; float tuck = def.rig != Rig.Lift ? 1 : Mathf.Clamp01(-seen); Place(crossbar, s.p + q * (c.p - s.p + new Vector3(0, 0, tuck * .55f)), q * c.q, R);
            }
            if (deck) { var d = rest[deck]; var H = new Vector3(0, .98f, -3.5f); var q = Quaternion.Euler(-16.6f * U.Smooth(0, 1, deckT), 0, 0); Place(deck, H + q * (d.p + new Vector3(0, 0, -3.45f * U.Smooth(0, 1, deckS)) - H), q * d.q, R); }
            if (turntable) { var t = rest[turntable]; var q = Quaternion.Euler(0, turn, 0); Place(turntable, t.p, q * t.q, R); }
            if (boom) { var b = rest[boom]; var y = Quaternion.Euler(0, turn, 0); var pv = turntable ? rest[turntable].p : Vector3.zero; var p = turntable ? pv + y * (b.p - pv) : b.p; var q = y * Quaternion.Euler(boomA, 0, 0); Place(boom, p, q * b.q, R); if (boom2) { var b2 = rest[boom2]; Place(boom2, p + q * (b2.p - b.p + new Vector3(0, 0, -3.8f * ext)), q * b2.q, R); } }
            if (outL) { float o = legs ? 1 : 0; legK = Mathf.MoveTowards(legK, o, Time.deltaTime); var l = rest[outL]; Place(outL, l.p + new Vector3(-.75f * legK, -.33f * legK, 0), l.q, R); var r = rest[outR]; Place(outR, r.p + new Vector3(.75f * legK, -.33f * legK, 0), r.q, R); }
            if (ramps) { var r = rest[ramps]; Place(ramps, r.p, Quaternion.Euler(Mathf.Lerp(-16.5f, 96, U.Smooth(0, 1, ramp)), 0, 0) * r.q, trailer.transform); }
        }
        float seen = -1, legK; static Player P_ => Player.I;
        /// Freezing a body's rotation throws its inertia away for good, so it has to be handed back or the truck never steers again.
        bool bolted;
        void Bolt(bool on) { if (on == bolted) return; bolted = on; v.rb.constraints = on ? RigidbodyConstraints.FreezeAll : RigidbodyConstraints.None; if (!on) { v.rb.inertiaTensor = v.inertia; v.rb.inertiaTensorRotation = Quaternion.identity; v.rb.WakeUp(); } }
        /// A cable turns things: a car on its wheels swings its hooked end round to face the pull, and one that is not gets rolled back onto them.
        void Swing(Line l, Vector3 d, float dt)
        {
            var o = l.load; bool pulling = winT > 0 && l.Dist < l.len + .4f || l.tension > 500; l.turn = Mathf.MoveTowards(l.turn, pulling ? 1 : 0, dt * (pulling ? .45f : 1.5f)); if (l.turn <= 0) { return; }
            float up = o.transform.up.y; if (o.Upright)
            {
                if (Mathf.Abs(l.lp.z) < o.half.z * .5f || o.rb.IsSleeping() || o.def.id == "driller") return; var f = (o.transform.forward * Mathf.Sign(l.lp.z)).Flat(); float e = Vector3.SignedAngle(f, -d.Flat(), Vector3.up); if (Mathf.Abs(e) > 172 && Mathf.Abs(o.rb.angularVelocity.y) < .1f) e = 172;
                o.slide = Mathf.Max(o.slide, l.turn * Mathf.InverseLerp(4, 25, Mathf.Abs(e))); float want = Mathf.Clamp(e * .03f, -.75f, .75f) * l.turn; if (Mathf.Abs(e) > 3) o.rb.AddTorque(Vector3.up * Mathf.Clamp((want - o.rb.angularVelocity.y) * 5, -4, 4), ForceMode.Acceleration); return;
            }
            // keep it off our own bumper while it comes over
            var rel = transform.InverseTransformPoint(o.Pos); float room = v.Rear - rel.z - o.half.y - Mathf.Abs(Vector3.Dot(o.transform.forward, transform.forward)) * o.half.z * .8f; if (Mathf.Abs(rel.x) < 3.5f && rel.z < v.Rear && room is < 1.4f and > -3 && o.rb.linearVelocity.magnitude < 3) { o.rb.AddForce(-transform.forward * (Mathf.Clamp(1.4f - room, 0, 1.5f) * 9 * l.turn), ForceMode.Acceleration); l.tight = true; }
            // roll it about its own length, top toward the truck, harder the longer you lean on it
            var fw = o.transform.forward; var ax = Vector3.Cross(o.transform.up, Vector3.up); if (up < -.75f) { var toward = Vector3.Cross(o.transform.up, -d.Flat().normalized); ax = Vector3.Dot(toward, fw) < 0 ? -fw : fw; if (l.side == 0) l.side = Mathf.Sign(Vector3.Dot(ax, fw)); ax = fw * l.side; } else { l.side = 0; ax = ax.normalized; }
            float w = Vector3.Dot(o.rb.angularVelocity, ax), goal = Mathf.Lerp(1.5f, .8f, Mathf.InverseLerp(.2f, .72f, up)) * l.turn; float need = Mathf.Clamp((goal - w) * 9, -6, 14) * l.turn; o.rb.AddTorque(ax * need, ForceMode.Acceleration); if (o.rb.linearVelocity.y < 1.0f && Physics.Raycast(o.Pos, Vector3.down, o.half.magnitude * .8f + .4f, Lay.GroundMask, QueryTriggerInteraction.Ignore)) o.rb.AddForce(Vector3.up * 9.81f * .62f * l.turn, ForceMode.Acceleration);
        }
        float pulled; void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Pose(); if (steel.Count > 0) { bool on = boomA > 1 || Mathf.Abs(turn) > 1 || ext > .01f || lines.Exists(l => l.Attached); if (steel[0].enabled != on) foreach (var c in steel) c.enabled = on; }
            if (boom && v.driven && Mathf.Abs(v.speed) > 6 && (turn != 0 || boomA > 0 || ext > 0) && !lines.Exists(l => l.Attached)) { hydT = .15f; turn = Mathf.MoveTowards(turn, 0, dt * 30); ext = Mathf.MoveTowards(ext, 0, dt * .4f); if (Mathf.Abs(turn) < 2) boomA = Mathf.MoveTowards(boomA, 0, dt * 14); }     // it folds itself away once he is really driving
            if (load && joint)
            {   // carry the end of the car on the lift: the anchor follows the crossbar
                var t = transform.InverseTransformPoint(hitch.position); float y = hitchTarget.y + (lift > 0 ? .52f * U.Smooth(0, 1, lift) : 0); joint.anchor = Vector3.MoveTowards(joint.anchor, new Vector3(Mathf.Clamp(t.x, -.05f, .05f), y, seen < -.05f ? joint.anchor.z : t.z - .15f), dt * .8f); if (loadFront) load.liftFront = lift > .18f; else load.liftRear = lift > .18f; load.handbrake = false;
                strain = joint.currentForce.magnitude; pulled = !strapBonus && strain > load.def.mass * 9.81f * 5.5f + 26000 && lift > .1f ? pulled + dt : 0; if (pulled > .12f) { if (Bot.on) Debug.Log($"INFO pop strain {strain:0} lift {lift:0.00} speed {v.speed:0.0}"); Unhook(true); oops?.Invoke("pop"); }     // one hard jolt is a pothole; a long one is goodbye
            }
            foreach (var l in lines)
            {
                if (!l.Attached) { l.tension = 0; continue; } if (l.load.frozen) { l.tension = 0; l.len = l.Dist + .02f; continue; }
                l.load.Grit(!l.load.Upright); Vector3 S = l.src.position, P = l.End; var d = P - S; float m = d.magnitude; if (m < .01f) continue; d /= m; if (deck && L0(l.load) is var dq && dq.z > -9.5f && Mathf.Abs(dq.x) < 2.2f && l.load.Upright)
                {   // the last few metres: rails keep it straight, and the rollers at the headboard keep it flat
                    var o = l.load; var f = o.transform.forward; if (Vector3.Dot(f, deck.forward) < 0) f = -f; float e = Vector3.SignedAngle(f.Flat(), transform.forward.Flat(), Vector3.up); if (Mathf.Abs(e) < 60) o.rb.AddTorque(Vector3.up * (e * .10f - o.rb.angularVelocity.y * 1.6f), ForceMode.Acceleration); o.rb.AddForce(-transform.right * (dq.x * 3.5f + Vector3.Dot(o.rb.linearVelocity, transform.right) * 2.5f), ForceMode.Acceleration); if (dq.z > -7.5f) d = -Vector3.Slerp(-d, transform.rotation * Quaternion.Euler(-16.6f * U.Smooth(0, 1, deckT), 0, 0) * Vector3.forward, .85f).normalized;
                } float max = l.max * pullMul; float T = 0; if (m > l.len) { float k = Mathf.Min(max / .30f, l.load.def.mass * 200); /* a stiffer cable than this flings a motorcycle about */ float c = Mathf.Min(max * .30f, l.load.def.mass * 5); float rv = Vector3.Dot(l.load.rb.GetPointVelocity(P) - v.rb.GetPointVelocity(S), d); T = Mathf.Clamp(k * (m - l.len) + c * rv, 0, max * 1.35f); if (Lifts(l)) T = Mathf.Min(T, l.load.def.mass * 9.81f * 2.2f); /* it hangs, it does not get flung */ }
                // Stuck on a lip or in the mud? Keep pulling and it lets go; on its side, it finds its feet.
                var L = l.load; l.stall = T > Mathf.Min(max * .55f, L.def.mass * 3) && L.rb.linearVelocity.magnitude < .35f ? Mathf.Min(1, l.stall + dt * .4f) : Mathf.Max(0, l.stall - dt * .5f); if (l.stall > .3f) { float k = l.stall - .3f; L.rb.AddForce((Vector3.up * .55f - d.Flat().normalized * .6f) * L.def.mass * 9.81f * k); if (!L.Upright) { var ax = Vector3.Cross(L.transform.up, Vector3.up); if (ax.sqrMagnitude > .01f) L.rb.AddTorque(ax.normalized * L.def.mass * 9.81f * L.half.y * 1.3f * k); } }
                if (def.crane && l.point != null && l.point.StartsWith("lifting") && T > 0) L.rb.AddTorque(Vector3.Cross(L.transform.up, Vector3.up) * 7 - L.rb.angularVelocity * .9f, ForceMode.Acceleration);
                l.tension = T; if (!(def.crane && l.point != null && l.point.StartsWith("lifting"))) { l.tight = false; Swing(l, d, dt); if (l.tight) l.tension = T *= .12f; } if (T <= 0) continue; l.load.rb.AddForceAtPosition(-d * T, P); var S2 = S; S2.y = Mathf.Lerp(transform.position.y + .4f, S.y, legs ? 1 : .25f); v.rb.AddForceAtPosition(d * T, S2);
                l.over = T > max * 1.28f ? l.over + dt : 0; if (l.over > 2.4f) { if (Bot.on) Debug.Log($"INFO snapping {l.load.State} tip {transform.InverseTransformPoint(S)} hook {transform.InverseTransformPoint(P)} T {T:0} of {max:0} boom {boomA:0} ext {ext:0.0} winT {winT:0.0} {State}"); l.over = 0; Au.At("snap", P); Fx.Sparks(P, 14); Detach(l); oops?.Invoke("snap"); }
            }
            // a car rolling off the bed: gently, and it stops when it gets to the bottom
            if (rolling) { if (Has(rolling) || U.FlatDist(rolling.Pos, v.Pos) > 25) rolling = null; else if (OnDeck(out bool on) != rolling || !on) { if ((rollT += dt) > .5f) { rolling.handbrake = true; rolling = null; } } else { rollT = 0; var u = rolling.rb.linearVelocity - v.rb.linearVelocity; if (u.magnitude > 2.4f) rolling.rb.AddForce(-u.normalized * (u.magnitude - 2.4f) * 4, ForceMode.Acceleration); } }
            // outriggers bolt the big rigs to the planet
            bool work = v.handbrake && Mathf.Abs(v.speed) < .3f && lines.Exists(l => l.Attached && !l.load.frozen); legs = work && v.Upright; bool fix = legs; Bolt(fix); v.gripMul = legs && !fix ? 1.5f * grip : grip;
            var a = (v.rb.linearVelocity - lastV) / dt; lastV = v.rb.linearVelocity; gT = U.Damp(gT, a.magnitude / 9.81f, 6, dt); if (Hauling && gT > maxG && Time.timeSinceLevelLoad > 3) maxG = gT;
            foreach (var s in strapped) if (def.rig == Rig.Trailer) { var p = new Vector3(0, .88f, SlotZ[s.slot] - s.center.z * Mathf.Sign(Vector3.Dot(s.transform.forward, trailer.transform.forward))); s.transform.localPosition = Vector3.MoveTowards(s.transform.localPosition, p, dt * 2); var q = Quaternion.LookRotation(Vector3.Dot(s.transform.forward, trailer.transform.forward) > 0 ? Vector3.forward : Vector3.back); s.transform.localRotation = Quaternion.RotateTowards(s.transform.localRotation, q, dt * 40); }
        }
        public float grip = 1; public float G => gT;
        void Update()
        {
            float dt = Time.deltaTime; if ((solidT -= dt) < 0) { solidT = .5f; if (ghosted.Count > 0) Solid(); if (trailer && P_.inCar && P_.inCar != v && U.FlatDist(P_.inCar.Pos, trailer.Pos) < 18) Ghost(P_.inCar); } hydT -= dt; winT -= dt; hydV = Mathf.MoveTowards(hydV, hydT > 0 ? .5f : 0, dt * 4); winV = Mathf.MoveTowards(winV, winT > 0 ? .55f : 0, dt * 4); hyd.volume = hydV * Au.sfx * Au.bed; win.volume = winV * Au.sfx * Au.bed; float ten = 0; foreach (var l in lines) ten = Mathf.Max(ten, l.tension / l.max); win.pitch = 1.15f - ten * .4f; hyd.pitch = load ? .85f : 1.05f;
            bool rev = v.driven && v.throttle < 0 && v.speed < .5f; if (rev && def.cls >= 1 && (beepT -= dt) < 0) { beepT = .9f; Au.At("beep_reverse", transform.position - transform.forward * 3, .28f, 1); }
        }
        void LateUpdate()
        {
            Pose(); foreach (var l in lines) { bool on = l.Attached || l.held; if (on && !l.vis) { l.vis = Fx.Cable(def.cls >= 3 ? .045f : .03f, new Color(.32f, .33f, .35f)); } if (l.vis) { l.vis.enabled = on; if (on) Fx.Hang(l.vis, l.src.position, l.End, l.held ? .6f : Mathf.Max(0, l.len - l.Dist)); } }
        }
        void Crash(float imp, Collision c) { if (load && !strapBonus && imp > 7) { Unhook(true); oops?.Invoke("pop"); } if (load) load.damage = Mathf.Clamp01(load.damage + imp * .003f); foreach (var s in strapped) s.damage = Mathf.Clamp01(s.damage + imp * .002f); }
        /// Drop everything and put the truck back on its wheels at p.
        public void Reset(Vector3 p, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); foreach (var l in lines) if (l.held || l.load && !Has(l.load)) Detach(l); var L = load; var rel = L ? Quaternion.Inverse(transform.rotation) * (L.transform.position - transform.position) : Vector3.zero; var rr = L ? Quaternion.Inverse(transform.rotation) * L.transform.rotation : Quaternion.identity; v.Teleport(p, q); if (L) L.Teleport(p + q * rel + Vector3.up * .1f, q * rr); if (trailer) trailer.Teleport(p + q * (new Vector3(0, 0, -1.6f - 8.6f)), q); lift = load ? Mathf.Max(0, lift) : -1; Physics.SyncTransforms();
        }
    }
}
