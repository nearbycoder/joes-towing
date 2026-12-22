using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    public class VDef
    {
        public string id, model, name; public float mass, power, top = 32, grip = 1.05f, steer = 36, comY = .55f, susp = .22f; public int cls; public string engine = "engine_car"; public string[] paints; public string paint2 = "#e8e8e8"; public bool trailer; public long value; public string size => cls switch { 0 => "tiny", 1 => "light", 2 => "medium", _ => "heavy" };
    }
    public static class Cars
    {
        static readonly string[] P = { "#1d2a44", "#7a1519", "#d8d9d6", "#22262b", "#8f959a", "#365c43", "#b9a27c", "#5a2c5e", "#c25a1c", "#2c6c86", "#e3c64a" };
        public static readonly Dictionary<string, VDef> All = new();
        /// What Darlene calls it on the radio.
        public static readonly Dictionary<string, string> Say = new() { ["sedan"] = "a sedan", ["hatch"] = "a hatchback", ["minivan"] = "a beige minivan", ["suv"] = "an SUV", ["sports"] = "a sports car", ["pickup"] = "a pickup", ["van"] = "a plumber's van", ["police"] = "one of Pickle's cruisers", ["limo"] = "a prom limo", ["classic"] = "an old classic", ["motorcycle"] = "a motorcycle", ["golfcart"] = "a golf cart", ["boat"] = "a boat", ["tractor"] = "a tractor", ["monster"] = "a monster truck", ["icecream"] = "an ice cream truck", ["foodtruck"] = "a barbecue truck", ["boxtruck"] = "a rental truck", ["rv"] = "an RV", ["bus"] = "a school bus", ["semi"] = "a big rig", ["wiener"] = "a giant hot dog", ["sleigh"] = "a sleigh", ["boxtrailer"] = "a freight trailer", ["tanker"] = "a cranberry tanker", ["cattle"] = "a cattle trailer" };
        static void A(string id, string name, float mass, int cls, float power = 90, float top = 32, string[] paints = null, string eng = "engine_car", bool trailer = false, long value = 9000, string paint2 = "#e8e8e8", float comY = .5f, string model = null, float steer = 36) => All[id] = new VDef { id = id, model = "Cars/" + (model ?? "car_" + id), name = name, mass = mass, cls = cls, power = power, top = top, paints = paints ?? P, engine = eng, trailer = trailer, value = value, paint2 = paint2, comY = comY, steer = steer };
        static Cars()
        {
            A("sedan", "Sensible Sedan", 1450, 1); A("hatch", "Smol Hatch", 1100, 1, 65, 30, new[] { "#a8bf3a", "#d9592c", "#4aa3b8", "#e8e4da", "#c9384a" }); A("minivan", "Gary's Minivan", 1900, 1, 95, 30, new[] { "#c9b48c" }); A("suv", "Suburban Assault Vehicle", 2200, 1, 130, 33); A("sports", "Midlife Crisis GT", 1400, 1, 260, 46, new[] { "#d42a1e", "#f2b51d", "#1d6fd1", "#0f1012", "#e96a12" }, value: 88000, comY: .4f); A("pickup", "Pickup (Aspirational)", 2300, 1, 150, 34, eng: "engine_small", comY: .62f); A("van", "Definitely A Plumber", 2400, 1, 100, 29, new[] { "#e8e8e4", "#d8d8d8", "#3a5a78" }, comY: .7f); A("police", "Trooper Pickle's Cruiser", 1800, 1, 220, 45, new[] { "#17181b" }, value: 42000);
            A("limo", "Prom Limo", 2700, 1, 120, 30, new[] { "#111214", "#efeee9" }, value: 60000, steer: 40); A("classic", "Elvis-Adjacent Classic", 2000, 1, 130, 31, new[] { "#e98fb0", "#6cc0c4", "#d43b34" }, value: 72000); A("motorcycle", "Mid-Divorce Motorcycle", 320, 0, 60, 42, new[] { "#a3161a", "#1b1c20", "#c46a18" }, "engine_small", comY: .35f); A("golfcart", "Getaway Golf Cart", 420, 0, 12, 9, new[] { "#2f7d43", "#e8e4d6", "#c9384a" }, comY: .35f);
            A("boat", "Reel Trouble", 1300, 1, 0, 30, new[] { "#2462b5", "#b51f2a" }, trailer: true, value: 24000, comY: .7f); A("tractor", "Grandpa's Tractor", 2600, 1, 60, 12, new[] { "#2f8a3a", "#c8321f" }, "engine_truck", comY: .75f); A("monster", "Tax Evader", 4400, 2, 520, 34, new[] { "#6fd31f" }, "engine_big", value: 120000, paint2: "#f2d21d", comY: 1.1f); A("icecream", "Mister Melty", 3200, 2, 90, 25, new[] { "#ffffff" }, "engine_small", comY: .8f, value: 31000); A("foodtruck", "Brisket Case", 5200, 2, 110, 25, new[] { "#2a7f78", "#b3452a" }, "engine_truck", paint2: "#f4d06a", comY: .95f, value: 65000);
            A("wiener", "The Oscar Mire", 4800, 2, 120, 27, new[] { "#ffffff" }, "engine_truck", comY: .8f, value: 99000); A("boxtruck", "Pensive Truck Rental", 5600, 2, 130, 27, new[] { "#f6b51c" }, "engine_truck", comY: 1.0f, value: 48000); A("rv", "The Midlife Cruiser", 6800, 2, 140, 27, new[] { "#b2542a", "#2c6c86", "#6b4a86" }, "engine_truck", paint2: "#e3b04a", comY: 1.0f, value: 76000); A("bus", "School-ish Bus", 9800, 2, 170, 26, new[] { "#f6b51c" }, "engine_truck", comY: 1.0f, value: 90000, steer: 42);
            A("semi", "Big Rig", 8200, 3, 330, 30, new[] { "#1f4fa3", "#7a1519", "#e8e8e4", "#2f6b46", "#28292d" }, "engine_big", comY: .9f, value: 140000, paint2: "#e8e8e8", steer: 40); A("sleigh", "A Sleigh (Roof Legal)", 900, 1, 0, 20, new[] { "#b3161b" }, trailer: false, value: 1225, comY: .4f); A("boxtrailer", "Sooner Or Later Freight", 9500, 3, trailer: true, value: 60000, comY: 1.3f, paints: new[] { "#ffffff" }); A("tanker", "Ocean Splat Cranberry Tanker", 13500, 3, trailer: true, value: 110000, comY: 1.5f, paints: new[] { "#ffffff" }); A("cattle", "Moo-vers & Shakers", 11000, 3, trailer: true, value: 80000, comY: 1.4f, paints: new[] { "#ffffff" });
        }
        public static readonly string[] Traffic = { "sedan", "sedan", "hatch", "suv", "suv", "pickup", "pickup", "van", "sedan", "boxtruck", "semi", "sports", "minivan2", "pickup", "bus", "hatch", "golfcart", "icecream", "foodtruck", "classic", "rv" };
    }

    public class Wheel { public Transform t; public Vector3 pos; public float r, spin, comp, load, slip; public bool front, left, drive, grounded, off, leg, single; public Quaternion rest; public Collider on; public Vector3 pt; }

    /// Raycast-suspension vehicle. Used for Joe's trucks, traffic, and everything that ends up on a hook.
    public class Vehicle : MonoBehaviour
    {
        public static readonly List<Vehicle> all = new(); public VDef def; public Rigidbody rb; public Material mat; public readonly List<Wheel> wheels = new(); public Transform model, body; public Lod lod; public Transform hookF, hookR, sideL, sideR, seat, seatR, door; public Vector3 half, center; public Transform[] exhaust; Transform steer_; Quaternion steer0; Vector3 steerAx; float steerSeen;
        public float throttle, steer, brake; public bool handbrake = true, engineOn, driven, dead, inGear = true, kinematicAI; public float damage; public float speed, rpm, steerAng; public bool head, strobe; public int blink; public Vector3 inertia; public float slide; public float gripMul = 1, powerMul = 1, brakeMul = 1, topMul = 1; public Action<float, Collision> onCrash; public bool liftFront, liftRear; public bool submerged, frozen, enterable; public int slot, ground = Lay.GroundMask; public float lastHit;
        AudioSource eng, skid; float engV, skidV; Vector4 la, lb; float smokeT; Mesh dent; Vector3 spawnP; Quaternion spawnR; public Color paint;
        static PhysicsMaterial metal;

        public static Vehicle Spawn(VDef d, Vector3 p, Quaternion r, Color? color = null, bool shadows = true)
        {
            var g = new GameObject(d.id); g.transform.SetPositionAndRotation(p, r); var v = g.AddComponent<Vehicle>(); double t0 = Bench.Now; v.Init(d, color, shadows); Bench.Took("vehicle", t0); return v;
        }
        public static Vehicle Spawn(string id, Vector3 p, float yaw, Color? c = null) => Spawn(Cars.All[id == "minivan2" ? "minivan" : id], p, Quaternion.Euler(0, yaw, 0), c);
        void Init(VDef d, Color? color, bool shadows)
        {
            all.Add(this); def = d; mat = new Material(Lib.world) { renderQueue = 1980 }; paint = color ?? U.Hex(U.Pick(d.paints)); Paint(paint, U.Hex(d.paint2)); model = Lib.Spawn(d.model, mat, transform, shadows).transform; body = U.Find(model, "body");
            hookF = U.Find(model, "hook_F"); hookR = U.Find(model, "hook_R"); sideL = U.Find(model, "hook_SL"); sideR = U.Find(model, "hook_SR"); seat = U.Find(model, "seat"); seatR = U.Find(model, "seat_R"); door = U.Find(model, "door"); steer_ = U.Find(model, "steering"); if (steer_) { steer0 = steer_.localRotation; steerAx = steer_.parent.InverseTransformDirection(transform.TransformDirection(new Vector3(0, .42f, -.9f))); } var ex = new List<Transform>(); foreach (var n in new[] { "exhaust_L", "exhaust_R" }) { var t = U.Find(model, n); if (t) ex.Add(t); } exhaust = ex.ToArray();
            rb = gameObject.AddComponent<Rigidbody>(); rb.mass = d.mass; rb.maxDepenetrationVelocity = 4; rb.excludeLayers = 1 << Lay.Person; /* people never shove trucks; they still cannot walk through them */ rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearDamping = .01f; rb.angularDamping = .35f; rb.solverIterations = 12; rb.solverVelocityIterations = 4; rb.maxAngularVelocity = 9;
            float cl = 1e9f; foreach (var t in model.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("wheel_"))
            {
                var mb = t.GetComponent<MeshFilter>(); float r = mb.sharedMesh.bounds.extents.y; string k = t.name.Substring(6); var w = new Wheel { t = t, pos = transform.InverseTransformPoint(t.position), r = r, front = k[0] == 'F', left = k.EndsWith("L") || k.Contains("L"), rest = t.localRotation, single = t.name is "wheel_F" or "wheel_R" }; w.drive = !w.front && !d.trailer; cl = Mathf.Min(cl, r);
                if (k == "F" || k == "R") { foreach (var s in new[] { -.22f, .22f }) wheels.Add(new Wheel { t = t, pos = w.pos + Vector3.right * s, r = r, front = w.front, left = s < 0, drive = !w.front, rest = w.rest }); } else wheels.Add(w);
            }
            if (d.trailer) foreach (var sx in new[] { -.6f, .6f }) { var b = body.GetComponent<MeshFilter>().sharedMesh.bounds; wheels.Add(new Wheel { pos = new Vector3(sx, .30f, transform.InverseTransformPoint(body.position).z + b.max.z * .72f), r = .30f, front = true, left = sx < 0, leg = true }); }
            if (d.id == "trailer_hauler") { half = new Vector3(1.3f, .6f, 7.8f); center = new Vector3(0, .8f, .8f); void B(Vector3 c, Vector3 s) { var bc = gameObject.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; } B(new Vector3(0, .62f, -.3f), new Vector3(2.4f, .34f, 14)); B(new Vector3(0, 1.65f, 7.9f), new Vector3(1.4f, .3f, 1.7f)); }
            else Colliders(wheels.Count > 0 ? cl * .62f : -99); if (!def.trailer && def.id != "driller") { Transform Mk(string n, float z) { var g = new GameObject(n).transform; g.SetParent(model, false); g.position = transform.TransformPoint(new Vector3(0, .55f, z)); return g; } if (!hookF) hookF = Mk("hook_F", Front); if (!hookR && !(def is TDef)) hookR = Mk("hook_R", Rear); } U.SetLayer(gameObject, Lay.Vehicle); var com = center; com.y = d.comY; if (wheels.Count > 0 && !d.trailer) { float a = -1e9f, b = 1e9f; foreach (var w in wheels) { a = Mathf.Max(a, w.pos.z); b = Mathf.Min(b, w.pos.z); } com.z = (a + b) / 2; } rb.centerOfMass = com; var sz = half * 2; rb.inertiaTensor = new Vector3(sz.y * sz.y + sz.z * sz.z, sz.x * sz.x + sz.z * sz.z, (sz.x * sz.x + sz.y * sz.y) * 1.25f) * (d.mass / 12); inertia = rb.inertiaTensor; rb.inertiaTensorRotation = Quaternion.identity;
            spawnP = transform.position; spawnR = transform.rotation; lod = Lod.Add(model.gameObject, half.z * 2); lod.keep = d is TDef;
        }
        static readonly Dictionary<string, float> roof = new(), under = new();
        /// How far down the floor is below a seat, where the shoes go.
        float Under(Transform s)
        {
            string k = def.model + s.name; if (under.TryGetValue(k, out float h)) return h; h = 9; var l = transform.InverseTransformPoint(s.position); foreach (var f in model.GetComponentsInChildren<MeshFilter>()) { var me = lod ? lod.Full(f) : f.sharedMesh; if (!me || !me.isReadable) continue; var x = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = me.vertices; var t = me.triangles; for (int i = 0; i < t.Length; i += 3) { Vector3 a = x.MultiplyPoint3x4(v[t[i]]), b = x.MultiplyPoint3x4(v[t[i + 1]]), c = x.MultiplyPoint3x4(v[t[i + 2]]); float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue; foreach (var o in new[] { new Vector2(0, .5f), new Vector2(.12f, .62f), new Vector2(-.12f, .62f) }) { float px = l.x + o.x, pz = l.z + o.y; float u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, w = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d; if (u < 0 || w < 0 || u + w > 1) continue; float y = l.y - (u * a.y + w * b.y + (1 - u - w) * c.y); if (y > .14f && y < h) h = y; } } }
            return under[k] = h;
        }
        /// Where the metal ends above the middle of it, this far along: somewhere for a cable to hold on to.
        public float Top(float z)
        {
            string k = def.model + (int)(z * 10); if (tops.TryGetValue(k, out float h)) return h; h = -9; foreach (var f in model.GetComponentsInChildren<MeshFilter>()) { var me = lod ? lod.Full(f) : f.sharedMesh; if (!me || !me.isReadable) continue; var x = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = me.vertices; var t = me.triangles; for (int i = 0; i < t.Length; i += 3) { Vector3 a = x.MultiplyPoint3x4(v[t[i]]), b = x.MultiplyPoint3x4(v[t[i + 1]]), c = x.MultiplyPoint3x4(v[t[i + 2]]); float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue; float px = .013f, u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (z - c.z)) / d, w = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (z - c.z)) / d; if (u >= 0 && w >= 0 && u + w <= 1) h = Mathf.Max(h, u * a.y + w * b.y + (1 - u - w) * c.y); } }
            return tops[k] = h > 0 ? h + .02f : center.y + half.y * .9f;
        }
        static readonly Dictionary<string, float> tops = new();
        /// Put somebody in a seat so that their head stays inside the cab.
        public void Sit(Transform p, Transform s)
        {
            string k = def.model + s.name; if (!roof.TryGetValue(k, out float h))
            {   // lowest bit of roof above the headrest
                h = 9; var l = transform.InverseTransformPoint(s.position); foreach (var f in model.GetComponentsInChildren<MeshFilter>()) { var me = lod ? lod.Full(f) : f.sharedMesh; if (!me || !me.isReadable) continue; /* somebody's head is not a roof */ var x = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = me.vertices; var t = me.triangles; for (int i = 0; i < t.Length; i += 3) { Vector3 a = x.MultiplyPoint3x4(v[t[i]]), b = x.MultiplyPoint3x4(v[t[i + 1]]), c = x.MultiplyPoint3x4(v[t[i + 2]]); float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue; foreach (var o in new[] { new Vector2(0, 0), new Vector2(0, .17f), new Vector2(.15f, 0), new Vector2(-.15f, 0) }) { float px = l.x + o.x, pz = l.z + o.y; float u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, w = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d; if (u < 0 || w < 0 || u + w > 1) continue; float y = u * a.y + w * b.y + (1 - u - w) * c.y - l.y; if (y > .68f && y < h) h = y; } } }
                roof[k] = h;
            }
            float sc = Mathf.Clamp((h - .06f) / 1.28f, .74f, .94f), sink = Mathf.Max(0, 1.28f * sc - (h - .05f)); p.SetParent(s, false); p.localPosition = Vector3.zero; p.rotation = transform.rotation; p.localScale = Vector3.one * sc; p.position -= transform.up * (.86f * sc + sink); var who = p.GetComponentInChildren<Person>(); if (who) who.wheel = s == seat ? steer_ : null; if (who) who.Legroom((Under(s) - sink) / sc);
        }
        public void Paint(Color a, Color b) { paint = a; mat.SetColor("_Paint", a.linear); mat.SetColor("_Paint2", b.linear); }
        /// Approximates the hull with up to six boxes, sliced along its length.
        public const int OnlyCars = ~(1 << Lay.Vehicle); static PhysicsMaterial grit; bool gritty;
        /// Sheet metal digs in when it is being rolled over, so a cable on the high side flips it instead of dragging it to Kansas.
        public void Grit(bool on) { if (gritty == on) return; gritty = on; grit ??= new PhysicsMaterial { dynamicFriction = 1.1f, staticFriction = 1.2f, frictionCombine = PhysicsMaterialCombine.Maximum }; foreach (var c in GetComponents<BoxCollider>()) c.sharedMaterial = on ? grit : metal; }
        void Colliders(float minY)
        {
            metal ??= new PhysicsMaterial { dynamicFriction = .45f, staticFriction = .5f, bounciness = .08f, frictionCombine = PhysicsMaterialCombine.Average }; var mf = body.GetComponent<MeshFilter>(); var vs = mf.sharedMesh.vertices; var b = mf.sharedMesh.bounds; int n = b.size.z > 3 ? 6 : 3; var off = transform.InverseTransformPoint(body.position); half = b.extents; center = b.center + off; var mn = new Vector3[n]; var mx = new Vector3[n]; var mnL = new Vector3[n]; var mxL = new Vector3[n]; for (int i = 0; i < n; i++) { mnL[i] = Vector3.one * 1e9f; mxL[i] = -mnL[i]; mn[i] = Vector3.one * 1e9f; mx[i] = -Vector3.one * 1e9f; }
            // use triangles so long flat panels count in every slice they cross
            var tr = mf.sharedMesh.triangles; float zs = b.size.z / n; for (int i = 0; i < tr.Length; i += 3) { Vector3 A = vs[tr[i]], B = vs[tr[i + 1]], C = vs[tr[i + 2]]; var lo = Vector3.Min(A, Vector3.Min(B, C)); var hi = Vector3.Max(A, Vector3.Max(B, C)); bool low = hi.y + off.y < minY; if (hi.x - lo.x < .03f && hi.y - lo.y < .03f && hi.z - lo.z < .03f) continue; int i0 = Mathf.Clamp((int)((lo.z - b.min.z) / zs), 0, n - 1), i1 = Mathf.Clamp((int)((hi.z - b.min.z - .02f) / zs), 0, n - 1); for (int k = i0; k <= i1; k++) { if (low) { mnL[k] = Vector3.Min(mnL[k], lo); mxL[k] = Vector3.Max(mxL[k], hi); } else { mn[k] = Vector3.Min(mn[k], lo); mx[k] = Vector3.Max(mx[k], hi); } } }
            void Low(int i) { if (mxL[i].x < mnL[i].x) return; var u = gameObject.AddComponent<BoxCollider>(); u.center = (mnL[i] + mxL[i]) / 2 + off; u.size = new Vector3(mxL[i].x - mnL[i].x, mxL[i].y - mnL[i].y, Mathf.Min(mxL[i].z - mnL[i].z, zs)); if (u.size.z >= zs * .99f) u.center = new Vector3(u.center.x, u.center.y, b.min.z + off.z + (i + .5f) * zs); u.sharedMaterial = metal; u.excludeLayers = OnlyCars; }
            for (int i = 0; i < n; i++) { if (mx[i].x < mn[i].x)
                {   // only something low here, like the tongue of a trailer: it slides over curbs, but not through a crane
                    Low(i); continue;
                } if (def.id == "boat") Low(i); float y0 = Mathf.Max(mn[i].y + off.y, minY), y1 = mx[i].y + off.y, tall = y1; if (def.id is "truck_heavy" or "truck_medium" or "truck_hauler" or "truck_rotator" or "truck_rollback" or "semi") y1 = Mathf.Min(y1, 3.0f); if (y1 - y0 < .1f) continue; float w = Mathf.Min(mx[i].x - mn[i].x, half.x * 2) * .94f; var c = gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(center.x, (y0 + y1) / 2, b.min.z + off.z + (i + .5f) * zs); c.size = new Vector3(w, y1 - y0, zs * (i == 0 || i == n - 1 ? .97f : 1.02f)); c.sharedMaterial = metal;
                // the top of a tall truck fits under every canopy in Tulsa, but not through a car on a cable
                if (tall > y1 + .05f) { var u = gameObject.AddComponent<BoxCollider>(); u.center = new Vector3(center.x, (y1 + tall) / 2, c.center.z); u.size = new Vector3(w, tall - y1, c.size.z); u.sharedMaterial = metal; u.excludeLayers = OnlyCars; } }
        }
        public float Front => center.z + half.z; public float Rear => center.z - half.z;
        public Vector3 Fwd => transform.forward; public bool Upright => transform.up.y > .72f; public Vector3 Vel => rb.linearVelocity; public float Kmh => speed * 3.6f; public float Mph => Mathf.Abs(speed) * 2.237f;
        /// Nothing in Tulsa does two hundred. If physics ever loses its temper, put things back the way they were.
        internal string State => $"touch {touch} now {Time.time:0.00} thr {throttle:0.00} brake {brake:0.00} hb {handbrake} eng {engineOn} dead {dead} gear {inGear} yaw {transform.eulerAngles.y:0} wheels {string.Join(",", wheels.ConvertAll(w => (w.grounded ? "g" : "-") + w.load.ToString("0")))}";
        string touch; float lean;
        /// A traffic light stops a car. It does not stop thirteen tons of tow truck with somebody's foot down.
        void Lean(Collision c, bool hit)
        {
            var t = TowTruck.Cur; if (!t || t.v != this && t.trailer != this || !t.v.driven || c.collider is not BoxCollider) return; var k = c.collider.GetComponent<Knockable>(); if (!k) return; var v = t.v; float m = v.rb.mass;
            if (hit) { if (m < 4500 || c.relativeVelocity.magnitude < 5) return; } else { if (Mathf.Abs(v.throttle) < .5f || Mathf.Abs(v.speed) > 1.5f) return; lean += Time.fixedDeltaTime; if (lean < (m > 4500 ? .5f : 1.6f)) return; }
            lean = 0; World.I.Knock(k, hit ? -c.relativeVelocity * .35f : v.Fwd * (Mathf.Sign(v.throttle) * 1.6f)); if (v.driven) CamRig.Shake(.25f);
        }
        void OnCollisionStay(Collision c) { if (c.collider.name == "steel") steelT = Time.time; if (rb && !rb.isKinematic && c.gameObject.layer == Lay.World) Lean(c, false); if (Bot.on) touch = $"{c.collider.name}/{c.collider.transform.root.name} imp {c.impulse} rel {c.relativeVelocity} kin {(c.rigidbody ? c.rigidbody.isKinematic : true)} at {Time.time:0.00}"; } Vector3 calmV, goodP; Quaternion goodQ = Quaternion.identity; int wild; static bool Bad(Vector3 v) => float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z); void Sane()
        {
            var v = rb.linearVelocity; if (Bad(rb.position) || Bad(v) || Bad(rb.angularVelocity)) { if (Bot.on) Debug.Log("INFO WILD NaN " + def.id); if (goodP != Vector3.zero) { rb.position = goodP; rb.rotation = goodQ; transform.SetPositionAndRotation(goodP, goodQ); } rb.linearVelocity = rb.angularVelocity = calmV = Vector3.zero; return; } goodP = rb.position; goodQ = rb.rotation; if (v.sqrMagnitude < 75 * 75 && (v - calmV).sqrMagnitude < 26 * 26 && rb.angularVelocity.sqrMagnitude < 80) { calmV = v; wild = 0; return; }
            if (Bot.on) Bot.wild++; if (Bot.on) Debug.Log($"INFO WILD {def.id} hit {touch} v {v} was {calmV} w {rb.angularVelocity} at {transform.position} t {(TowTruck.Cur ? TowTruck.Cur.State : "")}"); rb.linearVelocity = Vector3.ClampMagnitude(calmV, 30); rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, 1); if (++wild > 25) { calmV = Vector3.zero; wild = 0; }
        }
        public Vector3 Pos => transform.TransformPoint(center);
        void OnDestroy() { all.Remove(this); if (mat) Destroy(mat); if (dent) Destroy(dent); }
        public void Engine(bool on) { if (on == engineOn) return; engineOn = on; if (on && driven) Au.At("start", transform.position, .5f); if (on && !eng) { eng = Au.Loop(transform, def.engine, driven ? 90 : 45); skid = Au.Loop(transform, "skid", 60); } }

        void FixedUpdate() { double t0 = Bench.Now; FixedUpdate_(); Bench.Took("vehicle fixed", t0); }
        /// Height of the road under it. The body itself hangs a little lower or higher on its springs.
        public float GroundY { get { float y = 0; int n = 0; if (!kinematicAI) foreach (var w in wheels) if (w.grounded) { y += w.pt.y; n++; } return n > 0 ? y / n : transform.position.y + .06f; } }
        void FixedUpdate_()
        {
            if (kinematicAI || frozen) return; float dt = Time.fixedDeltaTime; Sane(); speed = Vector3.Dot(rb.linearVelocity, transform.forward); if (rb.IsSleeping() && throttle == 0) return;
            float top = def.top * topMul, vmax = Mathf.Abs(speed); float steerLim = def.steer * Mathf.Lerp(1, .22f, Mathf.InverseLerp(4, 32, vmax));
            if (driven && !handbrake && vmax > 8) { var lv = transform.InverseTransformDirection(rb.linearVelocity); steerLim = Mathf.Min(steerLim, Mathf.Atan(half.z * 1.25f * 12.5f / (vmax * vmax)) * Mathf.Rad2Deg + 2.5f + Mathf.Abs(Mathf.Atan2(lv.x, Mathf.Abs(lv.z))) * Mathf.Rad2Deg); }     // the whole stick is useful at every speed, and there is always enough left to catch a slide
            float aim = steer * steerLim; steerAng = Mathf.MoveTowards(steerAng, aim, dt * (!driven ? 160 : In.Mode == 0 && Mathf.Abs(aim) < 13 && aim * steerAng >= 0 && Mathf.Abs(aim) > Mathf.Abs(steerAng) ? Mathf.Lerp(95, 25, Mathf.InverseLerp(6, 26, vmax)) : 95)); /* a tapped key at speed is a nudge, not a lane change */ int nd = 0, ng = 0; foreach (var w in wheels) if (w.drive && !w.off) nd++;
            float thr = engineOn && !dead ? throttle : 0; float pw = def.power * 1000 * powerMul; float force = thr == 0 || nd == 0 ? 0 : Mathf.Min(pw / Mathf.Max(vmax, 2.2f), def.mass * 6.2f) * thr; if (thr > 0 && speed > top || thr < 0 && speed < -8) force = 0;
            float grip = def.grip * gripMul * (Sky.I ? Sky.I.Grip : 1); bool anySlip = false; float slipMax = 0; float k = 0; int nw = Mathf.Max(1, wheels.Count); float m0 = def.mass; float sag = def.susp * .45f; k = m0 * 9.81f / nw / sag; float c = 2 * Mathf.Sqrt(k * m0 / nw) * .42f;
            foreach (var w in wheels)
            {
                w.grounded = false; w.off = w.front ? liftFront : liftRear; if (w.off) { w.comp = 0; continue; } Vector3 up = transform.up, hub = transform.TransformPoint(w.pos); float reach = def.susp; var o = hub + up * .35f; if (!Physics.Raycast(o, -up, out var hit, .35f + w.r + reach * .55f, ground, QueryTriggerInteraction.Ignore) || hit.collider.attachedRigidbody == rb) { w.comp = Mathf.MoveTowards(w.comp, 0, dt); w.load = 0; continue; }
                float comp = reach * .55f + w.r + .35f - hit.distance; comp = Mathf.Clamp(comp, 0, reach * 1.3f); float vel = (comp - w.comp) / dt; w.comp = comp; if (driven && vel > 3 && vmax > 2 && Time.time > bumpT) { bumpT = Time.time + .16f; float hard = Mathf.Clamp01(vel / 8) * Mathf.InverseLerp(1, 12, vmax); Au.At("thud", hit.point, .5f * hard, .7f); CamRig.Shake(.24f * hard); } float N = Mathf.Max(0, k * comp + c * Mathf.Clamp(vel, -3, 3)); N = Mathf.Min(N, k * reach * 2.6f); w.load = N; w.grounded = true; w.on = hit.collider; w.pt = hit.point; ng++; rb.AddForceAtPosition(hit.normal * N, hit.point); if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(-hit.normal * N, hit.point);
                var rot = w.front ? Quaternion.AngleAxis(steerAng, up) : Quaternion.identity; var f = Vector3.ProjectOnPlane(rot * transform.forward, hit.normal).normalized; var s = Vector3.Cross(hit.normal, f); var pv = rb.GetPointVelocity(hit.point); if (hit.rigidbody) pv -= hit.rigidbody.GetPointVelocity(hit.point);
                float vf = Vector3.Dot(pv, f), vs = Vector3.Dot(pv, s); float share = m0 / nw; float Fs = -vs * share / dt * .32f * (1 - slide * .9f); float Fl = 0; if (w.drive) Fl += force / nd; float br = brake * brakeMul * m0 * 8.5f / nw; if (handbrake) br = Mathf.Max(br, (driven && !w.front || !driven) ? m0 * 7f / nw : 0); else if (w.leg) br = m0 * 6f / nw; else if (throttle == 0) br += m0 * (inGear && engineOn ? driven ? 1.6f : .35f : .12f) / nw; if (br > 0) Fl += Mathf.Clamp(-vf * share / dt * .5f, -br, br);
                float mu = grip * (Dirt(hit.collider) ? (driven ? .74f : .66f) : 1); if (handbrake && driven && !w.front && vmax > 5 && !(TowTruck.Cur && TowTruck.Cur.Hauling)) mu *= .6f; float max = N * mu; float mag = Mathf.Sqrt(Fs * Fs + Fl * Fl); if (mag > max) { float q = max / mag; Fs *= q; Fl *= q; w.slip = 1 - q; if (Mathf.Abs(vs) > 2.4f || handbrake && Mathf.Abs(vf) > 3) { anySlip = true; slipMax = Mathf.Max(slipMax, Mathf.Clamp01(Mathf.Abs(vs) / 7 + .2f)); } } else w.slip = 0;
                if (!Dirt(hit.collider) && (Mathf.Abs(vs) > 2.6f && w.slip > .1f || (handbrake || brake > .9f) && Mathf.Abs(vf) > 5 && w.slip > .05f || w.drive && w.slip > .3f && Mathf.Abs(speed) < 6 && Mathf.Abs(thr) > .8f) && (Sky.I == null || Sky.I.wet < .4f)) Glow.Skid(w, hit.normal, pv.sqrMagnitude > .3f ? pv.normalized : f, .35f + w.slip + Mathf.Abs(vs) * .06f);
                var F = f * Fl + s * Fs; var at = hit.point + up * Mathf.Max(0, Vector3.Dot(rb.worldCenterOfMass - hit.point, up)) * .55f; rb.AddForceAtPosition(F, at); if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(-F, hit.point);
                w.spin += vf / w.r * dt * Mathf.Rad2Deg; if (Mathf.Abs(vf) > 7 && Dirt(hit.collider) && UnityEngine.Random.value < .10f) Fx.Dust(hit.point, 1, .8f); else if (driven && Mathf.Abs(vf) > 9 && Sky.I && (Sky.I.wet > .4f || Sky.I.snow > .5f) && UnityEngine.Random.value < .12f) Fx.Smoke(hit.point + up * .15f, rb.linearVelocity * .25f + Vector3.up * .8f, .5f, new Color(.78f, .83f, .90f, .42f), .8f);
            }
            slide = Mathf.MoveTowards(slide, 0, dt * 2);
            if (ng > 0) { rb.AddForce(-transform.forward * speed * Mathf.Abs(speed) * .42f * (half.x * half.y)); if (driven) rb.AddForce(-transform.up * Mathf.Abs(speed) * m0 * .05f); }
            else if (driven && Vector3.Dot(transform.up, Vector3.up) > .2f) rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * m0 * 2.2f);
            if (def.id == "motorcycle" && ng > 0 && Upright) rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * m0 * 14 - rb.angularVelocity * m0 * .6f);
            // water
            submerged = false; if (transform.position.y < Map.WaterY && Map.RiverDist(transform.position.x, transform.position.z, out _) < 85) { submerged = true; float dep = Mathf.Clamp01((Map.WaterY - transform.position.y) / 1.6f); rb.AddForce(Vector3.up * m0 * 9.81f * .45f * dep); rb.AddForce(-rb.linearVelocity * m0 * .9f * dep); rb.AddTorque(-rb.angularVelocity * m0 * .9f * dep); if (rb.linearVelocity.magnitude > 1.5f && UnityEngine.Random.value < .3f) Fx.Splash(new Vector3(transform.position.x, Map.WaterY, transform.position.z) + UnityEngine.Random.insideUnitSphere.Flat() * 2, 3, 1.3f); }
            if (anySlip && driven) In.Buzz(slipMax * .35f); if (skid) { skidV = Mathf.MoveTowards(skidV, anySlip ? slipMax * .45f : 0, dt * 4); if (anySlip) foreach (var w in wheels) if (w.slip > .2f && w.grounded && UnityEngine.Random.value < .22f) Fx.Smoke(w.pt, Vector3.up * .5f - rb.linearVelocity * .08f, .45f + slipMax * .5f, new Color(.85f, .85f, .87f, .28f + .3f * slipMax), 1.2f); }
        }
        void Update() { double t0 = Bench.Now; Update_(); Bench.Took("vehicle upd", t0); }
        float engPitch = -1;
        /// Names come out of Unity as fresh strings; four wheels asking fifty times a second is a lot of paper.
        static readonly Dictionary<Collider, bool> dirt = new(); static bool Dirt(Collider c) { if (!dirt.TryGetValue(c, out bool d)) { if (dirt.Count > 3000) dirt.Clear(); dirt[c] = d = c.name == "terrain"; } return d; }
        void Update_()
        {
            if (steer_ && driven && Mathf.Abs(steerAng - steerSeen) > .2f) { steerSeen = steerAng; steer_.localRotation = Quaternion.AngleAxis(steerAng * 3.2f, steerAx) * steer0; }
            float dt = Time.deltaTime; if (!kinematicAI || UnityEngine.Random.value < .6f) foreach (var w in wheels) { if (w.t == null) continue; var p = w.pos; if (!kinematicAI) p.y += Mathf.Clamp(w.comp - def.susp * .55f, -def.susp * .6f, def.susp * .5f) + (w.off ? -.06f : 0); w.t.position = transform.TransformPoint(new Vector3(w.single ? 0 : p.x, p.y, p.z)); w.t.rotation = transform.rotation * Quaternion.Euler(0, w.front ? steerAng : 0, 0) * Quaternion.Euler(w.spin, 0, 0); }
            float av = Mathf.Abs(speed); if (engineOn) { float gearTop = Mathf.Max(6, def.top / 5f); float g = av / gearTop; int gear = Mathf.Min(4, (int)g); float f = Mathf.Min(1, g - gear); float tr = gear == 0 ? f : .45f + .55f * f; float want = Mathf.Max(.0f, Mathf.Lerp(tr, 1, Mathf.Abs(throttle) * .25f)); if (av < 1 && throttle != 0) want = .45f; rpm = U.Damp(rpm, want, 5, dt); } else rpm = 0;
            if (skid) skid.volume = skidV * Au.sfx * Au.bed; if (eng) { engV = Mathf.MoveTowards(engV, engineOn ? (driven ? .34f + .34f * Mathf.Abs(throttle) : .22f) : 0, dt * 2); eng.volume = engV * Au.sfx * Au.bed; float pt = .82f + rpm * 1.25f; if (Mathf.Abs(pt - engPitch) > (driven ? .004f : .03f)) eng.pitch = engPitch = pt; }
            if (engineOn && (driven || damage > .5f) && (smokeT -= dt) < 0) { smokeT = driven ? Mathf.Lerp(.28f, .05f, Mathf.Abs(throttle)) : .15f; if (driven) foreach (var e in exhaust) Fx.Smoke(e.position, transform.up * 1.4f + rb.linearVelocity * .75f, .22f, def.id == "truck_regret" ? new Color(.32f, .34f, .42f, .8f) : new Color(.25f, .25f, .27f, .28f + .4f * Mathf.Abs(throttle)), 1.3f); }
            if (damage > .75f && UnityEngine.Random.value < dt * 6) Fx.Smoke(transform.TransformPoint(new Vector3(0, 1, Front - .6f)), Vector3.up * 1.4f, .6f, new Color(.2f, .2f, .2f, .6f), 2);
            var a = new Vector4(head ? 1 : 0, (brake > .1f || handbrake && driven) ? 1 : 0, strobe ? 1 : 0, throttle < 0 && speed < .5f ? 1 : 0); var b = new Vector4(blink == -1 || blink == 2 ? 1 : 0, blink == 1 || blink == 2 ? 1 : 0, lb.z, 0); if (a != la || b != lb) { la = a; lb = b; mat.SetVector("_LightsA", a); mat.SetVector("_LightsB", b); }
        }
        public void Dirt(float d) { lb.z = -1; mat.SetVector("_LightsB", new Vector4(0, 0, d, 0)); lb = new Vector4(9, 0, d, 0); }

        /// Hanging on a cable and swinging into the truck: it knocks, and it swings back.
        void Bonk(Collision c)
        {
            var t = TowTruck.Cur; if (!t || c.rigidbody != t.v.rb || !t.lines.Exists(l => l.load == this) || wheels.Exists(w => w.grounded)) return; var ct = c.GetContact(0); float hit = Mathf.Abs(Vector3.Dot(c.relativeVelocity, ct.normal)); if (hit < .25f) return;
            rb.AddForceAtPosition(ct.normal * Mathf.Min(hit * .45f, 2.5f), Vector3.Lerp(rb.worldCenterOfMass, ct.point, .5f), ForceMode.VelocityChange); bonks++; if (Time.time - bonkT < .25f) return; bonkT = Time.time; Au.At("clank", ct.point, Mathf.Clamp01(.25f + hit * .3f), .75f); if (hit > .8f) { Fx.Sparks(ct.point, (int)Mathf.Clamp(hit * 6, 4, 18)); CamRig.Shake(Mathf.Min(.3f, hit * .1f)); }
        }
        float bonkT, bumpT; public int bonks; public float steelT = -9;
        void OnCollisionEnter(Collision c)
        {
            if (kinematicAI) { Traffic.I?.Bumped(this, c); return; } Bonk(c); lean = 0; if (c.gameObject.layer == Lay.World) Lean(c, true); float imp = c.impulse.magnitude / Mathf.Max(400, def.mass); if (imp < 1.1f) { if (imp > .4f && Time.time - lastHit > .3f) { lastHit = Time.time; Au.At("thud", c.GetContact(0).point, imp * .6f); } return; } lastHit = Time.time; var ct = c.GetContact(0);
            damage = Mathf.Clamp01(damage + (imp - 1.1f) * .022f); Au.At(imp > 5 ? "crash_big" : "crash_small", ct.point, Mathf.Clamp01(imp / 7) + .15f); Fx.Sparks(ct.point, (int)Mathf.Clamp(imp * 3, 3, 26)); if (imp > 2) Dent(ct.point, ct.normal, Mathf.Clamp(imp * .035f, .05f, .32f)); if (driven) CamRig.Shake(Mathf.Clamp01(imp / 9)); onCrash?.Invoke(imp, c);
        }
        void OnTriggerEnter(Collider o) { if (o.gameObject.layer != Lay.Prop || !rb) return; var k = o.GetComponent<Knockable>(); if (k && rb.GetPointVelocity(o.transform.position).magnitude > 2.2f) { var v = rb.linearVelocity; World.I.Knock(k, v); rb.linearVelocity *= 1 - Mathf.Min(.12f, 120 / rb.mass); if (driven) CamRig.Shake(.12f); } }
        /// Push nearby vertices inwards so crashes leave a mark.
        void Dent(Vector3 p, Vector3 n, float depth)
        {
            var mf = body.GetComponent<MeshFilter>(); if (!dent) { lod?.Own(mf); dent = Instantiate(mf.sharedMesh); mf.sharedMesh = dent; } var v = dent.vertices; var lp = body.InverseTransformPoint(p); var ln = body.InverseTransformDirection(n); if (Vector3.Dot(ln, transform.InverseTransformPoint(p) - center) > 0) ln = -ln; float R = .75f; int ch = 0; for (int i = 0; i < v.Length; i++) { float d = (v[i] - lp).sqrMagnitude; if (d < R * R) { float q = 1 - Mathf.Sqrt(d) / R; v[i] += ln * (depth * q * q * (.7f + .6f * Mathf.PerlinNoise(v[i].x * 9 + 5, v[i].y * 9 + v[i].z * 7))); ch++; } } if (ch > 0) { dent.vertices = v; }
        }
        public void Repair() { damage = 0; if (dent) { Destroy(dent); dent = null; body.GetComponent<MeshFilter>().sharedMesh = Lib.Prefab(def.model).transform.GetComponentsInChildren<MeshFilter>()[0].sharedMesh; foreach (var m in Lib.Prefab(def.model).GetComponentsInChildren<MeshFilter>()) if (m.name == "body") { var mf = body.GetComponent<MeshFilter>(); mf.sharedMesh = m.sharedMesh; lod?.Mine(mf, m.sharedMesh); } } }
        public void Teleport(Vector3 p, Quaternion r) { transform.SetPositionAndRotation(p, r); rb.position = p; rb.rotation = r; rb.linearVelocity = rb.angularVelocity = Vector3.zero; Physics.SyncTransforms(); foreach (var w in wheels) w.comp = def.susp * .45f; rb.WakeUp(); }
        public void Flip() { var f = transform.forward.Flat(); if (f.magnitude < .1f) f = Vector3.forward; Teleport(transform.position + Vector3.up * 1.2f, Quaternion.LookRotation(f)); }
        /// Total mass of everything hooked on, used for engine strain and sound.
        public bool Contains(Vector3 p, float pad) { var l = transform.InverseTransformPoint(p) - center; return Mathf.Abs(l.x) < half.x + pad && Mathf.Abs(l.z) < half.z + pad && Mathf.Abs(l.y) < half.y + pad; }
    }
}
