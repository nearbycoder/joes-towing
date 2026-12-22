using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    public struct Site { public Vector3 p; public float yaw; public Edge e; public Vector3 road; public bool ok; }

    /// Finds believable places for things to go wrong.
    public static class Place
    {
        static bool Far(Vector3 p, float a, float b) { float d = U.FlatDist(p, World.I.focus); return d > a && d < b; }
        static bool Clean(Vector3 p, float r) => !Physics.CheckSphere(p + Vector3.up * (r + .6f), r, 1 << Lay.World | 1 << Lay.Vehicle);
        /// Curb lane of a surface street.
        public static Site Curb(float a = 220, float b = 900, bool? major = null, float off = 2.0f)
        {
            for (int i = 0; i < 400; i++) { var e = U.Pick(Map.edges); if (e.hwy || e.ramp || e.len < 40) continue; var st = Map.streets.Find(x => x.name == e.name); if (st == null || major is bool m && st.major != m) continue; float s = UnityEngine.Random.Range(14, e.len - 14); var p = Map.Along(e, s, out var d); if (!Far(p, a, b) || Mathf.Abs(Map.HwyDist(p.x, p.z)) < 45 || Map.RiverDist(p.x, p.z, out _) < 110) continue; var r = Vector3.Cross(Vector3.up, d); var q = p + r * (st.major ? off : 1.1f); return new Site { p = q, yaw = Quaternion.LookRotation(d).eulerAngles.y, e = e, road = p, ok = true }; }
            return b < 4000 ? Curb(0, 9000, major, off) : default;
        }
        /// Highway: off = metres right of the lane centre. 4.6 is the shoulder, 14 is down the bank.
        public static Site Highway(float off = 4.6f, float a = 250, float b = 1700, float ramp = 225)
        {
            for (int i = 0; i < 500; i++)
            {
                int dir = UnityEngine.Random.Range(0, 2); float sg = dir == 0 ? 1 : -1; float s = UnityEngine.Random.value * Map.LoopLen; if (off > 7) s = Map.Gap(s); bool bad = false; foreach (var r in Map.ramps) { float c = Map.LoopS(r.side, r.at); float dd = Mathf.Abs(Mathf.DeltaAngle(s / Map.LoopLen * 360, c / Map.LoopLen * 360)) / 360 * Map.LoopLen; if (dd < ramp) bad = true; } if (bad) continue;
                Map.LoopAt(s, out var p, out var d); var right = Vector3.Cross(Vector3.up, d) * sg; d *= sg; Map.LoopAt(s + 40, out _, out var d3); Map.LoopAt(s - 40, out _, out var d4); if (Vector3.Angle(d3, d4) > 2 || !Far(p, a, b) || Map.Crossing(p.x, p.z, 45, out _) || Map.RiverDist(p.x, p.z, out _) < 150) continue; var q = p + right * (5 + off); if (off > 7) q.y = Map.Height(q.x, q.z); var lane = p + right * 5; return new Site { p = q, yaw = Quaternion.LookRotation(d).eulerAngles.y, road = lane, ok = true, e = Map.NearestEdge(lane, out _, out _) };
            }
            return b < 5000 ? Highway(off, 0, 9000, 150) : default;
        }
        public static Site Lot(float a = 200, float b = 900)
        {
            for (int i = 0; i < 300; i++) { var l = U.Pick(World.I.lots); var p = new Vector3(l.x, Map.Height(l.x, l.z), l.z); if (!Far(p, a, b)) continue; Map.NearestEdge(p, out _, out var on); return new Site { p = p, yaw = l.y - 400, road = on, ok = true }; } return Curb(a, b);
        }
        /// Muddy bank of the Arkansas, next to a bridge.
        public static Site River()
        {
            var best = default(Site); float bs = -1; foreach (var s in Map.streets) { if (s.ns || !s.major || s.a > -400 || s.c is > 100 or < -1900) continue; for (int side = -1; side <= 1; side += 2) for (float x = s.a; x < 200; x += 4) { float z = s.c + side * (s.hw + 15), rd = Map.RiverDist(x, z, out _); if (rd > 55 && rd < 59 && x > -450 && Map.RiverDist(x + 36, z, out _) > 86 && Map.Height(x + 36, z) > -.5f) { float d = U.FlatDist(new Vector3(x, 0, z), World.I.focus); float sl = 0; for (float q = 0; q < 34; q += 2) foreach (float w in new[] { -5f, 0, 5 }) sl = Mathf.Max(sl, Map.Height(x + q + 2, z + w) - Map.Height(x + q, z + w)); float sc = 9 + UnityEngine.Random.value + (d < 1500 ? .4f : 0) - Mathf.Max(0, sl - .7f) * 6; if (sc > bs) { bs = sc; best = new Site { p = new Vector3(x, Map.Height(x, z), z), yaw = 270 + UnityEngine.Random.Range(-25, 25), road = new Vector3(x + 38, 0, s.c), ok = true }; } } } }
            return best;
        }
        /// Under the lowest bridge in Tulsa.
        public static Site Bridge()
        {
            var l = new List<Site>(); foreach (var s in Map.streets) { if (!s.major) continue; foreach (var side in new[] { 0, 1, 2, 3 }) { float c = side == 0 ? 450 : side == 1 ? 1950 : side == 2 ? -1050 : -750; if (s.ns != (side % 2 == 0) || s.a > c - 40 || s.b < c + 40) continue; if (side == 0 || side == 2 ? s.c < -500 || s.c > 1700 : s.c < -850 || s.c > 250) continue; float o = -(12.0f + 4); var p = s.ns ? new Vector3(s.c + 3.5f, 0, c + o) : new Vector3(c + o, 0, s.c - 3.5f); l.Add(new Site { p = p, yaw = s.ns ? 0 : 90, road = p, ok = true }); } }
            U.Shuffle(l); l.Sort((x, y) => U.FlatDist(x.p, World.I.focus).CompareTo(U.FlatDist(y.p, World.I.focus))); return l.Count > 0 ? l[UnityEngine.Random.Range(0, Mathf.Min(4, l.Count))] : default;
        }
    }

    /// One call from dispatch. Subclass-free: each job is a coroutine built from the steps below.
    public class Job
    {
        public string id, title, who = "darlene", blurb, call; public long pay; public int xp, level = 1; public string need = "any"; public float mass = 1500; public Func<Job, IEnumerator> run; public bool story, rival, rerun; public int stars = 1;
        public string objective = "", hint = ""; public Vector3? marker; public float markerR = 6; public bool done, failed, paid; public string failWhy; public long tip; public float mult = 1; public readonly List<(string, long)> extra = new(); public float started, clock = -1; public string clockName; public Action onClock;
        public readonly List<Vehicle> cars = new(); public readonly List<Person> people = new(); public readonly List<Critter> critters = new(); public readonly List<GameObject> props = new(); public readonly List<Spot> spots = new(); public Vehicle main; public float smooth = -1, maxG, dmg0 = -1; public bool twin; public readonly Stack<IEnumerator> steps = new(); public float g0; public Person rider; public Vector3 siteP; public string doneLine; public float heat = -1; public string phase = ""; public Vehicle tgt; // phase and tgt: what the current step is about
        static TowTruck T => TowTruck.Cur; static Player P => Player.I;

        // ------------------------------------------------ can this truck do it?
        public bool Fits(TDef d) => need switch { "deck" => d.rig == Rig.Deck, "hauler" => d.rig == Rig.Trailer, "crane" => d.crane, "none" => true, "winch" => d.rig != Rig.Trailer && d.pull * 1000 >= mass * 5.2f, _ => d.rig != Rig.Trailer && d.maxTow >= mass };
        public string NeedText => need switch { "deck" => "Rollback flatbed", "hauler" => "Car hauler", "crane" => "Rotator", "none" => "Anything that rolls", "winch" => Fleet.All.Find(d => Fits(d)) is TDef w && w != Fleet.All[0] ? w.name + " or bigger" : "Any tow truck", _ => mass <= 2300 ? "Any tow truck" : mass <= 4200 ? "Hook Norris or bigger" : mass <= 5600 ? "Rollback or bigger" : mass <= 12000 ? "Medium wrecker or bigger" : "Heavy wrecker" };

        // ------------------------------------------------ building the scene
        public Vehicle Car(string v, Vector3 p, float yaw, float roll = 0, Color? c = null, float pitch = 0)
        {
            var d = Cars.All[v]; float lift = Mathf.Abs(roll) > 120 ? d.id == "motorcycle" ? .8f : 2.0f : Mathf.Abs(roll) > 45 ? 1.4f : .15f; var o = Vehicle.Spawn(d, p + Vector3.up * lift, Quaternion.Euler(pitch, yaw, roll), c); if (Mathf.Abs(roll) > 45) { var b = o.half; o.transform.position = new Vector3(p.x, p.y, p.z) + Vector3.up * (Mathf.Abs(roll) > 120 ? o.center.y + b.y + .1f : b.x + .12f) - Vector3.up * 0; if (Mathf.Abs(roll) <= 120) o.transform.position += o.transform.up * -o.center.y; o.rb.position = o.transform.position; }
            o.handbrake = true; cars.Add(o); main ??= o; return o;
        }
        public Person Npc(string id, Vector3 p, float yaw = 0, Pose pose = Pose.Stand) { twin |= Game.I.Twin(id); p.y = Person.Floor(p + Vector3.up * .5f); var q = Person.Spawn(id, p, yaw); q.pose = pose; people.Add(q); return q; }
        public Critter Animal(string id, Vector3 p) { p.y = Person.Floor(p + Vector3.up); var c = Critter.Spawn(id, p); critters.Add(c); return c; }
        public GameObject Prop(string m, Vector3 p, float yaw = 0, float scale = 1, bool body = false) { var g = new GameObject(m) { layer = body ? Lay.Prop : Lay.World }; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = Vector3.one * scale; var me = Lib.PropMesh(m); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = Lib.world; if (body) { var b = g.AddComponent<BoxCollider>(); b.center = me.bounds.center; b.size = me.bounds.size * .9f; g.AddComponent<Rigidbody>().mass = 30; } props.Add(g); return g; }
        public void Cones(Vector3 p, float yaw, int n = 5) { var q = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < n; i++) { var c = p + q * new Vector3(-2.2f + i * .55f, 0, -11 - i * 3.0f); c.y = Mathf.Max(Map.Height(c.x, c.z), p.y - .2f) + .02f; Prop("cone", c, i * 40, 1, true); } }
        public Spot Use(string label, Vector3 p, Action a, float hold = 0, float r = 1.9f) { var s = Spot.Add(label, p, a, hold, r); spots.Add(s); return s; }
        public Spot UseOn(string label, Transform t, Vector3 off, Action a, float hold = 0, float r = 1.9f) { var s = Spot.On(label, t, off, a, hold, r); spots.Add(s); return s; }
        public void Clean(bool keepLoad = false) { Cast.nick = null; while (steps.Count > 0) (steps.Pop() as IDisposable)?.Dispose(); /* a step that was cut short still gets to tidy up */ foreach (var s in spots) s.Remove(); spots.Clear(); if (rider) Game.I.StopRide(rider); foreach (var p in people) if (p) UnityEngine.Object.Destroy(p.gameObject); foreach (var c in critters) if (c) UnityEngine.Object.Destroy(c.gameObject); foreach (var c in cars) if (c) { if (T && T.Has(c)) { T.Unhook(); T.Unstrap(c); } if (T) foreach (var l in T.lines) if (l.load == c) T.Detach(l); if (P.inCar == c) P.Exit(true); UnityEngine.Object.Destroy(c.gameObject); } foreach (var p in props) if (p) UnityEngine.Object.Destroy(p); Player.Anchors.Clear(); Traffic.I.keepOut.Clear(); if (twin) { twin = false; Game.I.YardPeople(); } }
        public void Fail(string why) { if (done) return; failed = done = true; failWhy = why; }

        // ------------------------------------------------ steps
        public IEnumerator Go(Vector3 p, float r, string obj, string h = "") { phase = "go"; objective = obj; hint = h; marker = p; markerR = r; while (U.FlatDist(P.Pos, p) > r) yield return null; marker = null; hint = ""; }
        public IEnumerator Wait(Func<bool> f, string obj = null, string h = null) { if (obj != null) objective = obj; if (h != null) hint = h; while (!f()) yield return null; }
        public IEnumerator Stop() { while (P.inCar && Mathf.Abs(P.inCar.speed) > 1) yield return null; }
        /// Wait for the player to walk over and talk.
        public IEnumerator Chat(Person p, string obj, string script)
        {
            phase = "talk"; objective = obj; bool go = false; p.onTalk = () => go = true; p.look = P.body.head; marker = p.transform.position; markerR = 0; p.pose = Pose.Wave; while (!go) { hint = P.inCar ? $"Park it, then press {In.Key(Act.Enter)} to get out" : $"Walk up and press {In.Key(Act.Use)}"; yield return null; } p.pose = Pose.Stand; p.onTalk = null; marker = null; hint = ""; yield return Game.I.Scene(p, script);
        }
        /// Explains the next thing to do with whatever rig Joe is in.
        public string Hint(Vehicle v)
        {
            if (!T) return ""; var d = T.def; float dist = U.FlatDist(T.transform.position, v.Pos); string pre = ""; if (dist > 28) return "Bring the truck to the vehicle"; bool on = T.lines.Exists(l => l.load == v); if (T.Has(v)) return "";
            if (!v.Upright) return Pull(v, "It has to be on its wheels first. ");
            if (d.rig == Rig.Lift)
            {
                if (T.load == v) return ""; var n = T.Near(out bool f, out var dl, 12); if (n == v && P.InTruck) { if (T.CanHook(out _, out _)) return $"Press {In.Key(Act.Use)} to hook it"; float back = Mathf.Max(0, -dl.z), lim = .85f + d.cls * .08f; if (back < 1.2f && Mathf.Abs(dl.x) > lim) return "Crooked. Pull forward a truck length and try again"; string side = Mathf.Abs(dl.x) < .5f ? "lined up" : dl.x > 0 ? "steer right ▶" : "◀ steer left"; return $"Back up {(Save.D.mph ? back * 3.28f : back):0} {(Save.D.mph ? "ft" : "m")}   ·   {side}"; }
                return P.InTruck ? "Swing around and back up to its front or rear bumper" : pre + "Get in the truck and back up to it";
            }
            if (d.rig == Rig.Deck)
            {
                var od = T.OnDeck(out bool ok); if (od == v && ok) return $"Press {In.Key(Act.Use)} next to it to strap it down"; if (T.deckT < .95f) return $"Park with your tail toward it, then hold {In.Down_} to slide and tilt the bed"; if (!on) return T.Held != null ? "Carry the hook to its bumper" : "Get out and grab the winch hook at the front of the bed"; return $"Hold {In.WinchIn} to winch it up the bed";
            }
            return "";
        }
        string Pull(Vehicle v, string pre) { bool on = T.lines.Exists(l => l.load == v); if (on) return pre + $"Hold {In.WinchIn} to winch" + (T.lines.Count > 1 ? $"   ·   {In.Key(Act.Line)} switches cables" : ""); if (T.Held != null) return pre + "Carry the hook to a pull point"; return pre + (P.inCar ? "Park facing away with room to pull, then get out" : "Grab the winch hook at the back of the truck"); }
        public IEnumerator Load(Vehicle v, string obj)
        {
            objective = obj; while (!T.Has(v)) { phase = "load"; tgt = v; hint = Hint(v); marker = U.FlatDist(P.Pos, v.Pos) > 25 ? v.Pos : null; yield return null; }
            foreach (var l in T.lines) if (l.load == v) T.Detach(l); g0 = 0; T.maxG = 0; if (dmg0 < 0) dmg0 = v.damage; yield return Raise(v);
        }
        IEnumerator Raise(Vehicle v)
        {
            phase = "raise";             if (T.def.rig == Rig.Lift) { while (T.load == v && T.lift < .85f) { hint = $"Hold {In.Up_} to lift it off the ground"; yield return null; } }
            else if (T.def.rig == Rig.Deck) while (T.Has(v) && !T.Stowed) { hint = $"Hold {In.Up_} to bring the bed level"; yield return null; }
            if (!T.Has(v)) yield return Load(v, objective); hint = "";
        }
        /// Drag something until it satisfies `free`.
        public IEnumerator Drag(Vehicle v, Func<bool> free, string obj) { phase = "drag"; tgt = v; objective = obj; float ok = 0; while (ok < .7f) { hint = Pull(v, ""); marker = U.FlatDist(P.Pos, v.Pos) > 30 ? v.Pos : null; ok = free() ? ok + Time.deltaTime : 0; yield return null; } hint = ""; phase = ""; Au.Play("success", .6f); if (T.def.rig == Rig.Lift) foreach (var l in T.lines) if (l.load == v) T.Detach(l); }
        /// Everybody pushes: roll a rescued car onto the shoulder, straight, where a tow truck can get at it.
        public IEnumerator Straighten(Vehicle v)
        {
            if (Map.HwyDist(v.Pos.x, v.Pos.z) is var hd && Mathf.Abs(hd) > Map.DeckHW + 6 || v.Pos.y < Map.Deck - 1) yield break; var e = Map.NearestEdge(v.Pos, out float s, out _); if (!e.hwy) yield break; float mid = Mathf.Max(8.6f - v.half.x * .5f, 6.6f); foreach (float o in new[] { 0f, -5, 5, -9, 9, -13, 13, -18, 18, -24, 24 })
            {
                var c = Map.Along(e, Mathf.Clamp(s + o, 5, e.len - 5), out var d); var r = Vector3.Cross(Vector3.up, d); var p = c + r * (mid - 5); var q = Quaternion.LookRotation(d); if (Vector3.Dot(v.transform.forward, d) < -.3f && v.def.mass < 6000) { } bool hit = false; foreach (var x in Physics.OverlapBox(p + Vector3.up * 1.4f, new Vector3(v.half.x + .3f, .9f, v.half.z + 1.2f), q, 1 << Lay.Vehicle)) if (x.GetComponentInParent<Vehicle>() != v) { hit = true; break; } if (hit) continue;
                yield return Push(v, p, q); yield break;
            }
        }
        public IEnumerator Push(Vehicle v, Vector3 p, Quaternion q)
        {
                var from = v.transform.position; var q0 = v.transform.rotation; foreach (var l in T.lines) if (l.load == v) T.Detach(l); v.frozen = true; v.rb.isKinematic = true; v.rb.detectCollisions = false; p += q * new Vector3(0, 0, -v.center.z) + Vector3.up * .06f; Au.At("skid", v.Pos, .16f, .75f); for (float t = 0; t < 1; t += Time.deltaTime / 1.3f) { float k = Mathf.SmoothStep(0, 1, t); v.transform.SetPositionAndRotation(Vector3.Lerp(from, p, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .35f, Quaternion.Slerp(q0, q, k)); if (UnityEngine.Random.value < .4f) Fx.Dust(v.Pos, 2, 1); yield return null; }
                v.frozen = false; v.rb.isKinematic = false; v.rb.detectCollisions = true; v.Teleport(p, q); v.handbrake = true; Au.At("thud", v.Pos, .6f);
        }
        public IEnumerator Upright(Vehicle v, string obj) { v.onCrash += (i, c) => { }; bool tip = false; yield return Drag(v, () => { if (!tip && v.transform.up.y is > .4f and < .72f && v.rb.angularVelocity.sqrMagnitude > .12f) { tip = true; Game.I.Slow(1.1f); Au.At("whoosh", v.Pos, .8f, .5f); } return v.Upright && v.rb.linearVelocity.magnitude < 1.2f; }, obj); Save.D.flips++; Hud.Toast("Back on its wheels!", Ui.Green); Fx.Dust(v.Pos, 20, 2); CamRig.Shake(.6f); yield return new WaitForSeconds(.6f); yield return Straighten(v); }
        public (string name, Vector3 p, float yaw) PickDrop(bool far = false)
        {
            var l = new List<(string name, Vector3 p, float yaw)>(); foreach (var d in Map.Drops) if (!(mass > 5000 && d.name.Contains("Yard"))) l.Add(d); l.Sort((a, b) => U.FlatDist(a.p, P.Pos).CompareTo(U.FlatDist(b.p, P.Pos))); return l[Mathf.Min(l.Count - 1, far ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(0, 3))];
        }
        public IEnumerator Deliver(Vehicle v, (string name, Vector3 p, float yaw) d, string obj = null)
        {
            float near = 9 + v.half.z * .7f; obj ??= "Haul it to " + d.name; var from = P.Pos; pay += (long)(U.FlatDist(from, d.p) * .035f * (1 + mass / 6000)); Traffic.I.keepOut.Add(new Bounds(d.p, new Vector3(26, 20, 26))); objective = obj;
            bool was = false; while (true)
            {
                phase = "deliver"; tgt = v; marker = d.p; markerR = 9; float q = U.FlatDist(v.Pos, d.p); bool has = T.Has(v); if (has) was = q < near || was && q < near + 8; if (!has && q > near + (was ? 12 : 3.5f)) { yield return Load(v, "It got away! Hook it back up"); objective = obj; continue; }
                if (q < near || !has) { hint = T.def.rig == Rig.Deck ? has ? T.deckT > .9f ? $"Undo the straps ({In.Key(Act.Use)}) and let it roll off" : $"Stop, then hold {In.Down_} to tilt the bed" : "Let it roll clear" : $"Stop and press {In.Key(Act.Use)} to drop it"; if (!has && v.rb.linearVelocity.magnitude < .8f && (T.OnDeck(out bool onb) != v || !onb)) break; } else hint = ""; yield return null;
            }
            foreach (var l in T.lines) if (l.load == v) T.Detach(l); v.handbrake = true; marker = null; hint = ""; if (rider && rider.transform.parent) Out(rider); Fx.Dust(v.Pos, 10, 1.4f);
        }
        /// End of the line: the passenger gets out, and steps back from the truck.
        void Out(Person p)
        {
            rider = null; var r = T.transform.right.Flat().normalized; var at = T.transform.TransformPoint(new Vector3(T.v.half.x + .8f, 0, T.v.seatR ? T.transform.InverseTransformPoint(T.v.seatR.position).z : 0)); Game.I.StopRide(p); at.y = Person.Floor(at + Vector3.up); p.transform.SetPositionAndRotation(at, Quaternion.LookRotation(r)); p.scripted = false; p.pose = Pose.Stand; p.look = P.body.head; p.Go(at + r * 2.5f, 1.4f, () => p.transform.rotation = Quaternion.LookRotation(-r)); Au.At("door_shut", at, .6f);
        }
        /// Customer climbs in and makes conversation. A good answer is worth money.
        public IEnumerator Ride(Person p) { rider = p; people.Remove(p); people.Add(p); objective = "Let your passenger hop in"; hint = "Hold still a second. Passenger side."; yield return Game.I.StartRide(p); hint = ""; }
        public void Tip(long n, string why) { tip += n; if (n != 0) extra.Add((why, n)); }
        public void Clock(float secs, string name, Action a) { clock = secs; clockName = name; onClock = a; }
    }

    /// Runs the board, the current job and the money.
    public class Dispatch : MonoBehaviour
    {
        public static Dispatch I; public Job cur; public readonly List<Job> offers = new(); Coroutine co; float ringT = 25, refreshT; public Job ringing; float ringing_; public int doneHere; public string lastFail;
        void Awake() => I = this;
        public bool Busy => cur != null;
        public void Fill(bool fresh = false) { if (fresh) offers.Clear(); offers.RemoveAll(j => j.story); int want = 4 + (Save.Yard("cb") ? 2 : 0); for (int guard = 0; offers.Count < want && guard < 60; guard++) { var j = Jobs.Make(); if (j == null || offers.Exists(o => o.title == j.title || o.id == j.id && o.need == j.need && guard < 40)) continue; offers.Add(j); } if (Save.Flag("ending") && !offers.Exists(o => o.rerun)) offers.Insert(0, Story.Rerun()); var s = Story.Next(); if (s != null) offers.Insert(0, s); }
        public static int Today => (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays;
        public void Accept(Job j)
        {
            if (Busy) return; offers.Remove(j); ringing = null; Hud.Ring = null; cur = j; j.started = Time.time; TowTruck.Cur.maxG = 0; if (TowTruck.Cur.Hauling && TowTruck.Cur.load) TowTruck.Cur.Unhook(); co = StartCoroutine(Go(j)); Au.Play("success", .5f); if (j.id == "training") Hud.Banner(j.title, "LEARN THE ROPES. AND THE CABLES."); else Hud.Banner(j.title, j.story ? "STORY CALL" : "NEW CALL"); Save.Write();
        }
        IEnumerator Go(Job j)
        {
            if (!string.IsNullOrEmpty(j.call)) Talk.Say(j.call); var inner = Safe(j.run(j), j); while (inner.MoveNext()) { if (j.done) break; yield return inner.Current; } if (!j.failed) j.done = true; if (j.id == "training") School(j, !j.failed); else if (j.failed) Failed(j); else yield return Finish(j);
        }
        /// Flattens nested coroutines so a failure can interrupt them, and an exception never strands the player.
        static IEnumerator Safe(IEnumerator e, Job j) { var st = j.steps; st.Clear(); st.Push(e); while (st.Count > 0) { if (j.done) yield break; bool more; object c = null; try { more = st.Peek().MoveNext(); if (more) c = st.Peek().Current; } catch (Exception x) { Debug.LogException(x); j.Fail("Darlene lost the paperwork. (That one's a bug. Sorry.)"); yield break; } if (!more) { st.Pop(); continue; } if (c is IEnumerator n) { st.Push(n); continue; } yield return c; } }
        void Update()
        {
            float dt = Time.deltaTime; if (cur != null) { if (cur.clock > 0 && !cur.done) { cur.clock -= dt; if (cur.clock <= 0) { cur.clock = -1; cur.onClock?.Invoke(); } } if (cur.smooth > 0 && TowTruck.Cur && TowTruck.Cur.Hauling) { float g = TowTruck.Cur.G; if (g > .42f) { cur.smooth -= dt * (g - .3f) * 16 * .01f * 6; } } return; }
            if ((ringT -= dt) < 0 && !Talk.I.Speaking && !Game.I.Paused && Player.I.InTruck) { ringT = UnityEngine.Random.Range(50, 90); if (offers.Count == 0) Fill(); var fit = offers.FindAll(o => o.Fits(TowTruck.Cur.def)); if (fit.Count > 0) { ringing = fit.Exists(f => f.story) && UnityEngine.Random.value < .7f ? fit.Find(f => f.story) : U.Pick(fit); ringing_ = 14; Au.Play("phone", .7f); } }
            if (ringing != null) { if (ringing_ is > 6 and < 13 && (int)(ringing_ / 3.5f) != (int)((ringing_ - dt) / 3.5f) && !Talk.I.Speaking) Au.Play("phone", .55f); ringing_ -= dt; Hud.Ring = ringing; if (In.Down(Act.Yes) || In.Down(Act.Phone) && false) { } if (ringing_ < 0) { ringing = null; Hud.Ring = null; } } else Hud.Ring = null; if ((refreshT -= dt) < 0) { refreshT = 150; if (offers.Count > 2) offers.RemoveAt(offers.Count - 1); Fill(); }
        }
        public void Ring(float t) => ringT = t;
        public void Cancel(string why = "Job dropped. Darlene sighed so hard the lights dimmed.") { if (cur == null) return; cur.Fail(why); if (co != null) StopCoroutine(co); Talk.Hush(); Talk.Drop(); if (cur.id == "training") School(cur, false); else Failed(cur); }
        void School(Job j, bool finished) { cur = null; Game.I.EndScene(); foreach (var c in j.cars) if (c) Fx.Dust(c.Pos, 14, 1.8f); j.Clean(); Training.After(finished); }
        void Failed(Job j) { cur = null; Game.I.EndScene(); Au.Play("fail", .4f); Hud.Banner("Job lost", j.failWhy ?? ""); j.Clean(); if (j.story) Fill(); ringT = 20; Player.I.locked = false; Game.I.Failed(j); }
        /// What it says on the invoice.
        static string Bill(Job j) => j.need switch { "tow" or "deck" => "Hookup and mileage", "winch" => j.mass > 4000 ? "Heavy recovery, by the hour" : "Winch-out and tow", "crane" => "Rotator, four-hour minimum", "hauler" => "Three cars, one invoice", _ => "Service call" };
        IEnumerator Finish(Job j)
        {
            var T = TowTruck.Cur; var rows = new List<(string, long)> { (Bill(j), j.pay) }; float dmg = j.main ? Mathf.Max(0, j.main.damage - Mathf.Max(0, j.dmg0)) : 0; long total = j.pay; void Row(string s, long v) { if (v == 0) return; rows.Add((s, v)); total += v; } foreach (var e in j.extra) Row(e.Item1, e.Item2);
            if (dmg < .02f && j.main) Row("Not a scratch on it", (long)(j.pay * .15f)); else if (dmg > .12f) Row(dmg > .5f ? "It was like that when I got there" : "New dents (free)", -(long)(j.pay * Mathf.Min(.35f, dmg * .5f))); if (T.strapBonus && j.main) Row("Safety chains", (long)(j.pay * .08f)); if (j.smooth >= 0) Row(j.smooth > .75f ? "Smooth as butter" : j.smooth > .35f ? "Mostly smooth" : "It is soup now", (long)(j.pay * (j.smooth - .35f) * .6f));
            if (j.main) { if (dmg < .02f) Save.D.cleanBest = Mathf.Max(Save.D.cleanBest, ++Save.D.clean); else if (dmg > .12f) Save.D.clean = 0; if (dmg < .02f && Save.D.clean > 1) Row($"{Save.D.clean} clean tows in a row", (long)(j.pay * Mathf.Min(.25f, Save.D.clean * .025f))); } if (Save.D.daily != Today && j.pay > 0) { Save.D.daily = Today; Row("First call of the day", Math.Min(j.pay, 3000)); }
            float up = (Save.Yard("sign") ? .05f : 0) + (Save.Yard("billboard") ? .10f : 0) + (Save.Yard("statue") ? .25f : 0); if (up > 0) Row("Word of mouth", (long)(total * up)); if (total < 10) total = 10; int xp = (int)(j.xp * (Save.Yard("doghouse") ? 1.1f : 1)); int l0 = Save.Level; Save.D.money += total; Save.D.earned += total; Save.D.xp += xp; Save.D.jobs++; if (j.id is "first" or "gary2" or "auction" or "roof" or "tornado" or "home" or "gary") Save.D.garys++; if (j.main) Save.D.tows++; if (j.story) { Save.D.story = Mathf.Max(Save.D.story, Story.Index(j.id) + 1); } if (j.id == "sleigh") Save.Set(Save.Xmas);
            Hud.Results(j.title, rows, total, xp, l0 != Save.Level); if (!string.IsNullOrEmpty(j.doneLine)) Talk.Say(j.doneLine); cur = null; doneHere++; Plaques.Check(); Save.Write(); Fill(); ringT = UnityEngine.Random.Range(14, 28); if (l0 != Save.Level) Game.I.LevelUp(l0, Save.Level); Game.I.JobDone(j); float t = 0; var site = Player.I.Pos; while (t < 60 && U.FlatDist(site, Player.I.Pos) < 70) { t += Time.deltaTime; if (cur != null && t > 4) break; yield return null; } j.Clean();
        }
    }
}
