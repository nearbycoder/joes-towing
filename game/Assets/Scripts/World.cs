using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// Marks the trigger collider of something Joe can run over.
    public class Knockable : MonoBehaviour { public World.Batch batch; public int index; public string model; }

    /// Builds Tulsa from Map + the Blender kit and draws it with GPU instancing.
    public partial class World : MonoBehaviour
    {
        public static World I; public const float Chunk = 128;
        public class Batch
        { public string model; public Mesh mesh; public Material mat; public List<Matrix4x4> m = new(); public float range; public bool shadow, big; public Mesh far, mini; Vector4[] ball; internal Acc[] acc; Matrix4x4[] spot; internal bool tree, car, spots;
            /// Where the dark spot under every one of them goes. Worked out once.
            internal Matrix4x4[] Spots()
            {
                if (spot != null && spot.Length == m.Count) return spot; tree = model.StartsWith("tree"); car = model.StartsWith("pk_"); var e = mesh.bounds.extents; spots = (tree || car || shadow) && (range <= 500 || tree) && (tree || car || e.x <= 2.5f && e.z <= 2.5f && e.y >= .25f); spot = new Matrix4x4[m.Count]; if (!spots) return spot;
                for (int i = 0; i < spot.Length; i++) { var x = m[i]; if (x.m11 == 0) continue; var p = x.GetPosition(); p.y += .06f; if (tree) p += new Vector3(.5f, 0, .5f); spot[i] = Matrix4x4.TRS(p, x.rotation, new Vector3(Mathf.Max(.3f, e.x * (tree ? .95f : car ? 1.4f : 1.2f)), 1, Mathf.Max(.3f, e.z * (tree ? .95f : car ? 1.25f : 1.2f)))); } return spot;
            }
            /// Centre and radius of every instance, for culling.
            public Vector4[] Balls { get { if (ball == null || ball.Length != m.Count) { ball = new Vector4[m.Count]; var c = mesh.bounds.center; float r = mesh.bounds.extents.magnitude; for (int i = 0; i < ball.Length; i++) { var x = m[i]; Vector4 q = x.MultiplyPoint3x4(c); q.w = r * Mathf.Max(x.GetColumn(1).magnitude, .01f); ball[i] = q; } } return ball; } } }
        class ChunkData { public Bounds b; public Dictionary<string, Batch> batches = new(); Batch[] every; /* the same, quick to walk through */ public Batch[] Every { get { if (every == null || every.Length != batches.Count) { every = new Batch[batches.Count]; batches.Values.CopyTo(every, 0); } return every; } } public GameObject colliders; public MeshCollider ground; public bool any; public float d; }
        readonly Dictionary<Vector2Int, ChunkData> chunks = new(); readonly List<ChunkData> list = new();
        readonly Dictionary<Vector2Int, List<Vector4>> taken = new();     // placed footprints: x0 z0 x1 z1
        System.Random rnd; Transform root; public float drawScale = 1, lodScale = 1; public int drawn; public long tris; public static bool snow;
        public readonly List<Vector3> hubcaps = new(); public readonly List<Vector3> lots = new(), parks = new(), churches = new(); public readonly List<Vector3> signals = new(); public readonly List<(Matrix4x4 m, Vector3 node)> lamps = new(); public readonly List<Matrix4x4> streetlights = new(); public static readonly Vector3 LampOffset = new(0, 7.6f, 2.4f); public readonly List<Vector3> lampPts = new(); public bool ready; readonly List<(TextMesh t, Vector3 p)> texts = new();

        static readonly HashSet<string> knock = new() { "streetlight", "stopsign", "streetsign", "mailbox", "hydrant", "dumpster", "bench", "portapotty", "haybale", "barrel", "cone", "shrub", "crate", "sofa", "guardrail", "tree2", "trashcan", "newsbox", "meter", "bins", "flamingo", "gnome", "grill", "sg_speed", "sg_nopark", "sg_deer", "sg_66", "sg_hole", "fencewood", "fencepicket", "hedge", "pallets", "tires", "decolamp", "bikerack", "vending", "tubeman", "picnic", "trampoline", "hoop", "flowers", "weeds", "sigbox" };
        static readonly HashSet<string> tinted = new() { "house1", "house2", "house3", "trailerhome", "warehouse", "brownstone", "repairshop", "shop", "shed", "container", "st_donut", "st_guitar", "st_bbq", "st_books", "st_liquor", "st_diner", "bz_mattress", "bz_storage", "bz_hotel" };
        static float RangeOf(string n)
        {
            if (n.StartsWith("pk_")) return 300; if (n.StartsWith("st_")) return 900; if (n.StartsWith("bz_") || n.StartsWith("mid")) return 1500; if (n.StartsWith("py_")) return 420; if (n.StartsWith("mu")) return 380; if (n.StartsWith("sg_")) return 120;
            return n switch { "gnome" or "flamingo" or "grill" or "manhole" or "meter" or "weeds" or "flowers" or "trashcan" or "newsbox" or "bikerack" or "sigbox" or "vending" => 95, "cone" or "mailbox" or "hydrant" or "bench" or "shrub" or "stopsign" or "streetsign" or "barrel" or "crate" or "sofa" or "hubcap" or "bins" or "tires" or "pallets" or "planter" or "picnic" or "woodpile" or "hoop" => 130, "fencewood" or "fencepicket" or "hedge" or "shed" or "pool" or "trampoline" or "swingset" or "dumpster" or "portapotty" or "haybale" or "fence" or "guardrail" or "barrier" or "projectcar" or "busstop" or "tubeman" => 210, "streetlight" or "trafficlight" or "utilpole" or "decolamp" or "pennants" or "flagpole" or "container" or "pipes" => 340, "tree1" or "tree2" or "tree3" or "tree4" or "tree5" or "tree6" => 460, "house1" or "house2" or "house3" or "trailerhome" => 620, _ => 1700 };
        }

        ChunkData At(float x, float z)
        {
            var k = new Vector2Int(Mathf.FloorToInt(x / Chunk), Mathf.FloorToInt(z / Chunk));
            if (!chunks.TryGetValue(k, out var c)) { c = new ChunkData { b = new Bounds(new Vector3((k.x + .5f) * Chunk, 10, (k.y + .5f) * Chunk), new Vector3(Chunk + 24, 60, Chunk + 24)) }; chunks[k] = c; list.Add(c); }
            return c;
        }
        public Batch Put(string model, Vector3 p, float yaw, float scale = 1)
        {
            var c = At(p.x, p.z); if (!c.batches.TryGetValue(model, out var b)) { var mesh = Lib.PropMesh(model); if (!mesh) return null; b = new Batch { model = model, mesh = mesh, far = Lib.Far(mesh), mini = Lib.Far(mesh, true), mat = model.StartsWith("pk_") ? Lib.parked : tinted.Contains(model) ? Lib.house : Lib.Leafy(mesh, RangeOf(model) < 600) ? Lib.leaf : Lib.world, range = RangeOf(model), big = RangeOf(model) >= 600, shadow = model != "centeruniverse" && model != "cans" && model != "spill" }; c.batches[model] = b; }
            var mx = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one * scale); b.m.Add(mx); if (model == "trafficlight") lamps.Add((mx, signals[^1])); else if (model == "streetlight") { streetlights.Add(mx); lampPts.Add(mx.MultiplyPoint3x4(LampOffset)); } else if (model == "decolamp") lampPts.Add(p + Vector3.up * 4.0f); var top = p.y + b.mesh.bounds.max.y * scale; if (top > c.b.max.y) c.b.Encapsulate(new Vector3(c.b.center.x, top, c.b.center.z)); c.b.Encapsulate(new Vector3(p.x, p.y, p.z)); return b;
        }
        // ---- placement bookkeeping
        bool Free(float x0, float z0, float x1, float z1)
        {
            for (int i = Mathf.FloorToInt(x0 / 64); i <= Mathf.FloorToInt(x1 / 64); i++) for (int j = Mathf.FloorToInt(z0 / 64); j <= Mathf.FloorToInt(z1 / 64); j++)
                if (taken.TryGetValue(new Vector2Int(i, j), out var l)) foreach (var r in l) if (x0 < r.z && x1 > r.x && z0 < r.w && z1 > r.y) return false;
            return true;
        }
        void Take(float x0, float z0, float x1, float z1)
        {
            for (int i = Mathf.FloorToInt(x0 / 64); i <= Mathf.FloorToInt(x1 / 64); i++) for (int j = Mathf.FloorToInt(z0 / 64); j <= Mathf.FloorToInt(z1 / 64); j++)
            { var k = new Vector2Int(i, j); if (!taken.TryGetValue(k, out var l)) taken[k] = l = new List<Vector4>(); l.Add(new Vector4(x0, z0, x1, z1)); }
        }
        void Reserve(Vector3 c, float hx, float hz) => Take(c.x - hx, c.z - hz, c.x + hx, c.z + hz);
        static Bounds Foot(string model, float yaw)
        {
            var b = Lib.PropMesh(model).bounds; int q = Mathf.RoundToInt(yaw / 90) & 3; var c = Quaternion.Euler(0, q * 90, 0) * b.center; var s = q % 2 == 0 ? b.size : new Vector3(b.size.z, b.size.y, b.size.x); return new Bounds(c, s);
        }
        /// Place a building if its footprint is clear of everything else.
        bool TryPut(string model, float x, float z, float yaw, float pad = 1.5f, bool force = false)
        {
            var f = Foot(model, yaw); float x0 = x + f.min.x - pad, x1 = x + f.max.x + pad, z0 = z + f.min.z - pad, z1 = z + f.max.z + pad;
            if (!force)
            {
                if (!Free(x0, z0, x1, z1)) return false; float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, r = Mathf.Max(x1 - x0, z1 - z0) / 2; if (Mathf.Abs(Map.HwyDist(cx, cz)) < r + 32) return false; if (Map.RiverDist(cx, cz, out _) < r + 80) return false;
                for (int i = 0; i < 4; i++) { float px = (i & 1) == 0 ? x0 : x1, pz = (i & 2) == 0 ? z0 : z1; if (Mathf.Abs(Map.Height(px, pz)) > .4f || Map.OnStreet(px, pz, 1.0f)) return false; }
            }
            Take(x0, z0, x1, z1); Put(model, new Vector3(x, 0, z), yaw); return true;
        }

        // =====================================================================================================
        public IEnumerator Build(Action<float, string> progress)
        {
            I = this; root = transform; rnd = new System.Random(918); Map.Build(); progress(.02f, "Surveying Tulsa"); yield return null;
            var sw = System.Diagnostics.Stopwatch.StartNew(); IEnumerator Breathe() { if (sw.ElapsedMilliseconds > 40) { sw.Restart(); yield return null; } } bool Late() { if (sw.ElapsedMilliseconds <= 40) return false; sw.Restart(); return true; }
            // reserve named places first so nothing builds on top of them
            Reserve(new Vector3(232, 0, -40), 44, 30); Reserve(Map.Rival, 24, 24); Reserve(Map.Driller, 16, 14); Reserve(new Vector3(Map.Whale.x, 0, Map.Whale.z + 10), 50, 60); Reserve(Map.Arena, 60, 58); Reserve(Map.Hands, 12, 12); Reserve(Map.PrayerTower, 20, 20); Reserve(Map.DriveIn, 50, 48); Reserve(Map.Auction, 46, 60); Reserve(Map.Scrap, 46, 52); Reserve(Map.Universe, 20, 22);
            foreach (var d in Map.Drops) if (d.name.StartsWith("Wrench")) { bool e = d.yaw == 90; Reserve(d.p + new Vector3(e ? -6 : 6, 0, 0), 18, 16); }

            progress(.05f, "Pouring concrete"); yield return Streets(); yield return null; Highway(); yield return Breathe(); progress(.18f, "Filling exactly one pothole");
            Landmarks(); yield return Breathe();
            for (int i = -3; i < 14; i++) { for (int j = -12; j < 4; j++) Block(i * 150, j * 150); progress(Mathf.Lerp(.2f, .5f, (i + 3) / 17f), "Zoning the drive-thrus"); yield return Breathe(); }
            Clear(new Vector3(944, 0, -341), 26); Outskirts(); StreetFurniture(); yield return Breathe();
            // terrain
            int x0 = Mathf.FloorToInt((Map.X0 - 420) / Chunk), x1 = Mathf.CeilToInt((Map.X1 + 420) / Chunk), zz0 = Mathf.FloorToInt((Map.Z0 - 420) / Chunk), zz1 = Mathf.CeilToInt((Map.Z1 + 420) / Chunk);
            for (int i = x0; i < x1; i++) { for (int j = zz0; j < zz1; j++) Terrain(i, j); progress(Mathf.Lerp(.55f, .95f, (i - x0) / (float)(x1 - x0)), "Unrolling Oklahoma"); yield return Set_(Late, (i + 1) * Chunk); yield return Breathe(); }
            yield return FlushGround(); yield return Set_(Late); Water(); Limits(); ready = true; progress(1, "Good enough");
        }

        // ---- terrain -------------------------------------------------------------------------------------------
        void Terrain(int ci, int cj)
        {
            float ox = ci * Chunk, oz = cj * Chunk; bool inside = ox > Map.X0 - 40 && ox < Map.X1 && oz > Map.Z0 - 40 && oz < Map.Z1; int N = inside ? 32 : 10; float st = Chunk / N; var h = new float[N + 3, N + 3]; bool flat = true;
            for (int i = 0; i < N + 3; i++) for (int j = 0; j < N + 3; j++) { h[i, j] = Map.Height(ox + (i - 1) * st, oz + (j - 1) * st); if (Mathf.Abs(h[i, j]) > .01f) flat = false; }
            var mb = new MB(); MB far = null; if (flat) { mb.Quad(new(ox, 0, oz), new(ox, 0, oz + Chunk), new(ox + Chunk, 0, oz + Chunk), new(ox + Chunk, 0, oz), Mt.Grass); }
            else
            {
                for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
                {
                    float y = h[i + 1, j + 1], x = ox + i * st, z = oz + j * st; var n = new Vector3(h[i, j + 1] - h[i + 2, j + 1], 2 * st, h[i + 1, j] - h[i + 1, j + 2]).normalized; var m = Mt.Grass;
                    float rd = Map.RiverDist(x, z, out _); if (rd < 72 && y < -1.2f) m = y < -3.2f ? Mt.Mud : Mt.Dirt; else if (n.y < .72f) m = Mt.Dirt; else if (y < -.5f) m = Mt.Dirt;
                    mb.Vert(new Vector3(x, y, z), n, m);
                }
                far = inside ? Patch(mb, N, .35f, false) : null; Patch(mb, N, .012f, true, mb);
            }
            Add(mb, far == null ? Pour.Flat : Pour.Hill); if (far != null) Add(far, Pour.HillFar); if (inside) { var c = At(ox + 1, oz + 1); c.ground = Hard(mb, "terrain", root); c.ground.enabled = false; }
        }
        /// Big squares where the ground is flat, small ones where it is not. Most of Oklahoma turns out to be two triangles.
        static MB Patch(MB g, int N, float eps, bool near, MB into = null)
        {
            var o = into ?? new MB(); var id = into != null ? null : new Dictionary<int, int>(); int V(int k) { if (into != null) return k; if (!id.TryGetValue(k, out int w)) { id[k] = w = o.v.Count; o.v.Add(g.v[k]); o.n.Add(g.n[k]); o.c.Add(g.c[k]); o.a.Add(g.a[k]); o.b.Add(g.b[k]); } return w; }
            void Sq(int x, int y, int s)
            {
                int A = y * (N + 1) + x, B = A + s, C = A + s * (N + 1), D = C + s; bool ok = true; if (s > 1) { float a = g.v[A].y, b = g.v[B].y, c = g.v[C].y, d = g.v[D].y; for (int j = 0; j <= s && ok; j++) for (int i = 0; i <= s && ok; i++) { int k = A + j * (N + 1) + i; float u = i / (float)s, w = j / (float)s; if (Mathf.Abs(Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), w) - g.v[k].y) > eps || g.c[k].r != g.c[A].r || near && Vector3.Dot(g.n[k], g.n[A]) < .9985f) ok = false; } }
                if (!ok) { s /= 2; Sq(x, y, s); Sq(x + s, y, s); Sq(x, y + s, s); Sq(x + s, y + s, s); return; }
                int p = V(A), q = V(B), r = V(C), t = V(D); if (Mathf.Abs(g.v[A].y - g.v[D].y) < Mathf.Abs(g.v[B].y - g.v[C].y)) { o.t.Add(p); o.t.Add(r); o.t.Add(t); o.t.Add(p); o.t.Add(t); o.t.Add(q); } else { o.t.Add(p); o.t.Add(r); o.t.Add(q); o.t.Add(q); o.t.Add(r); o.t.Add(t); }
            }
            int top = N; while ((top & 1) == 0 && top > 1) top /= 2; int step = top > 1 ? N / top : N; for (int y = 0; y < N; y += step) for (int x = 0; x < N; x += step) Sq(x, y, step); return o;
        }
        void Water()
        {
            var mb = new MB(); var p = Map.RiverPts; var path = new List<Vector3>(); var right = new List<Vector3>();
            for (int i = 0; i < p.Length; i++) { var a = p[Mathf.Max(0, i - 1)]; var b = p[Mathf.Min(p.Length - 1, i + 1)]; var d = (b - a).normalized; path.Add(new Vector3(p[i].x, Map.WaterY, p[i].y)); right.Add(new Vector3(d.y, 0, -d.x)); }
            mb.Sweep(path, right, new Vector2(-88, 0), new Vector2(88, 0), Mt.Water); mb.Rect(Map.Whale.x - 34, 84, Map.Whale.x + 34, 152, -1.1f, Mt.Water); mb.Spawn("water", root, false).GetComponent<Renderer>().sharedMaterial = Lib.water;
        }
        void Limits()
        {
            void W(float x, float z, float sx, float sz) { var g = new GameObject("edge of the known world") { layer = Lay.World }; g.transform.SetParent(root); g.transform.position = new Vector3(x, 30, z); g.AddComponent<BoxCollider>().size = new Vector3(sx, 120, sz); }
            float mx = (Map.X0 + Map.X1) / 2, mz = (Map.Z0 + Map.Z1) / 2; W(Map.X0 - 2, mz, 4, 4000); W(Map.X1 + 2, mz, 4, 4000); W(mx, Map.Z0 - 2, 5000, 4); W(mx, Map.Z1 + 2, 5000, 4);
        }

        // ---- streets -------------------------------------------------------------------------------------------
        IEnumerator Streets()
        {
            int done = 0; foreach (var s in Map.streets)
            {   if (++done % 3 == 0) yield return null;   // split into intersection-to-intersection pieces
                var cuts = new List<(float c, Street o)>(); foreach (var o in Map.streets) if (o.ns != s.ns && o.c >= s.a - 1 && o.c <= s.b + 1 && s.c >= o.a - 1 && s.c <= o.b + 1) cuts.Add((o.c, o)); cuts.Sort((a, b) => a.c.CompareTo(b.c));
                for (int i = 0; i + 1 < cuts.Count; i++) { float a = cuts[i].c + cuts[i].o.hw + 3, b = cuts[i + 1].c - cuts[i + 1].o.hw - 3; if (b > a) Segment(s, a, b, cuts[i + 1].o, cuts[i].o); }
                if (s.ns) foreach (var c in cuts) Crossing(s, c.o);
            }
        }
        static Vector3 SP(Street s, float along, float off, float y = 0) => s.ns ? new Vector3(s.c + off, y, along) : new Vector3(along, y, s.c - off);
        void Crossing(Street n, Street e)
        {
            var mb = new MB(); float hx = n.hw + 3, hz = e.hw + 3, x = n.c, z = e.c; bool N = n.b > z + 1, S = n.a < z - 1, E = e.b > x + 1, W = e.a < x - 1; var road = n.major || e.major ? Mt.Asphalt : Mt.AsphaltOld;
            mb.Rect(x - (W ? hx : n.hw), z - (S ? hz : e.hw), x + (E ? hx : n.hw), z + (N ? hz : e.hw), 0, road);
            void Corner(float sx, float sz, bool a, bool b)
            {   // sidewalk corner, or a straight bit of sidewalk across the top of a T
                float x0 = x + sx * n.hw, x1 = x + sx * (n.hw + (b ? 3 : n.Walk)), z0 = z + sz * e.hw, z1 = z + sz * (e.hw + (a ? 3 : e.Walk)); mb.Box(new Vector3(Mathf.Min(x0, x1), -.2f, Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), .13f, Mathf.Max(z0, z1)), Mt.Walk);
            }
            Corner(1, 1, N, E); Corner(-1, 1, N, W); Corner(1, -1, S, E); Corner(-1, -1, S, W);
            void Top(bool open, float ax0, float az0, float ax1, float az1) { if (!open) mb.Box(new Vector3(ax0, -.2f, az0), new Vector3(ax1, .13f, az1), Mt.Walk); }
            Top(N, x - n.hw, z + e.hw, x + n.hw, z + e.hw + e.Walk); Top(S, x - n.hw, z - e.hw - e.Walk, x + n.hw, z - e.hw); Top(E, x + n.hw, z - e.hw, x + n.hw + n.Walk, z + e.hw); Top(W, x - n.hw - n.Walk, z - e.hw, x - n.hw, z + e.hw);
            if (n.major && e.major)
            {   // crosswalks
                for (int k = 0; k < 11; k++) { float q = -n.hw + .6f + k * (2 * n.hw - 1.8f) / 10; if (N) mb.Rect(x + q, z + e.hw + .5f, x + q + .55f, z + e.hw + 2.6f, .016f, Mt.White); if (S) mb.Rect(x + q, z - e.hw - 2.6f, x + q + .55f, z - e.hw - .5f, .016f, Mt.White); if (E) mb.Rect(x + n.hw + .5f, z + q, x + n.hw + 2.6f, z + q + .55f, .016f, Mt.White); if (W) mb.Rect(x - n.hw - 2.6f, z + q, x - n.hw - .5f, z + q + .55f, .016f, Mt.White); }
                signals.Add(new Vector3(x, 0, z)); if (S) Put("trafficlight", new Vector3(x + n.hw + 2.1f, .1f, z + e.hw + 2.1f), 180 + 0); if (N) Put("trafficlight", new Vector3(x - n.hw - 2.1f, .1f, z - e.hw - 2.1f), 0); if (W) Put("trafficlight", new Vector3(x + n.hw + 2.1f, .1f, z - e.hw - 2.1f), 270); if (E) Put("trafficlight", new Vector3(x - n.hw - 2.1f, .1f, z + e.hw + 2.1f), 90);
                if (S) Sign(e.name, new Vector3(x + 5.7f, 6.85f, z + e.hw + 1.4f), 0); if (N) Sign(e.name, new Vector3(x - 5.7f, 6.85f, z - e.hw - 1.4f), 180); if (W) Sign(n.name, new Vector3(x + n.hw + 1.4f, 6.85f, z - 5.7f), 90); if (E) Sign(n.name, new Vector3(x - n.hw - 1.4f, 6.85f, z + 5.7f), 270);
            }
            else { if (!n.major && S) Put("stopsign", new Vector3(x + n.hw + .9f, .1f, z - e.hw - 2.5f), 180); if (!n.major && N) Put("stopsign", new Vector3(x - n.hw - .9f, .1f, z + e.hw + 2.5f), 0); if (!e.major && W) Put("stopsign", new Vector3(x - n.hw - 2.5f, .1f, z - e.hw - .9f), 270); if (!e.major && E) Put("stopsign", new Vector3(x + n.hw + 2.5f, .1f, z + e.hw + .9f), 90); }
            Lay_(mb, "x", Pour.Flat);
        }
        /// Green blade sign, readable by drivers heading along 'yaw'.
        void Sign(string t, Vector3 p, float yaw)
        {
            t = t.Replace(" / Route 66", ""); var q = Quaternion.Euler(0, yaw, 0); var m = new Mt("#1f6b3a", .5f); var mb = new MB(); float w = .9f + t.Length * .115f; Vector3 r = q * Vector3.right * w, u = Vector3.up * .26f, f = q * Vector3.forward * .03f; mb.Quad(p - r - u - f, p - r + u - f, p + r + u - f, p + r - u - f, m); mb.Quad(p + r - u + f, p + r + u + f, p - r + u + f, p - r - u + f, m); var tx = Lib.Text3D(t, .42f, Color.white, root, p - f * 1.4f, q); mb.Spawn("blade", root, false).transform.SetParent(tx.transform, true); texts.Add((tx, p));
        }

        // ---- highway -------------------------------------------------------------------------------------------
        void Highway()
        {
            float L = Map.LoopLen; int n = Mathf.CeilToInt(L / 8); float st = L / n; const int per = 14; float hw = Map.DeckHW;
            for (int k = 0; k < n; k += per)
            {
                var mb = new MB(); var path = new List<Vector3>(); var right = new List<Vector3>(); for (int i = k; i <= Mathf.Min(n, k + per); i++) { Map.LoopAt(i * st, out var p, out var d); path.Add(p); right.Add(Vector3.Cross(Vector3.up, d)); }
                HwyTop(mb, path, right, hw); mb.Sweep(path, right, new(hw, -1.4f), new(-hw, -1.4f), Mt.Barrier); mb.Sweep(path, right, new(hw, 0), new(hw, -1.4f), Mt.Barrier); mb.Sweep(path, right, new(-hw, -1.4f), new(-hw, 0), Mt.Barrier);
                foreach (var g in new[] { -1f, 1f }) { mb.Sweep(path, right, new(g > 0 ? 1.15f : -1.3f, .02f), new(g > 0 ? 1.3f : -1.15f, .02f), Mt.Yellow); mb.Sweep(path, right, new(g > 0 ? 8.7f : -8.85f, .02f), new(g > 0 ? 8.85f : -8.7f, .02f), Mt.White); }
                mb.Sweep(path, right, new(-.38f, 0), new(-.12f, .85f), Mt.Barrier); mb.Sweep(path, right, new(-.12f, .85f), new(.12f, .85f), Mt.Barrier); mb.Sweep(path, right, new(.12f, .85f), new(.38f, 0), Mt.Barrier);
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    var d = (path[i + 1] - path[i]).normalized; foreach (var g in new[] { -1f, 1f }) { var a = path[i] + right[i] * (g * 5f) + Vector3.up * .02f; var r = right[i] * .07f; mb.Quad(a - r, a - r + d * 3, a + r + d * 3, a + r, Mt.White); }
                    float s = (k + i + .5f) * st; Map.LoopAt(s, out var mp, out _);
                    foreach (var g in new[] { -1f, 1f })
                    {
                        if (NearRamp(mp + right[i] * g * hw)) continue; Vector3 A = path[i] + right[i] * (g * (hw - .15f)), B = path[i + 1] + right[i + 1] * (g * (hw - .15f)); bool bridge = Map.Crossing(mp.x, mp.z, 30, out _) || Map.RiverDist(mp.x, mp.z, out _) < 90; float h = bridge ? 1.0f : .78f;
                        if (!bridge && (k + i) % 12 is 4 or 5 or 6) continue;     // the bits people keep driving through
                        var o = right[i] * .14f; var up = Vector3.up * h; mb.Quad(A - o + up, B - o + up, B + o + up, A + o + up, bridge ? Mt.Barrier : Mt.Steel); mb.Quad(A + o, A + o + up, B + o + up, B + o, bridge ? Mt.Barrier : Mt.Steel); mb.Quad(B - o, B - o + up, A - o + up, A - o, bridge ? Mt.Barrier : Mt.Steel);
                    }
                    if ((k + i) % 3 == 0 && Map.RiverDist(mp.x, mp.z, out _) < 85) foreach (var g in new[] { -7f, 0f, 7f }) { var p = path[i] + right[i] * g; mb.Box(new Vector3(p.x - .9f, -9, p.z - .9f), new Vector3(p.x + .9f, 5.8f, p.z + .9f), Mt.Concrete); }
                    if ((k + i) % 5 == 0) Put("streetlight", path[i], Quaternion.LookRotation(right[i]).eulerAngles.y, 1.15f);
                }
                Lay_(mb, "highway", Pour.Tall);
            }
            // underpass walls
            foreach (var s in Map.streets) if (s.major) for (int side = 0; side < 4; side++)
            {
                if (s.ns != (side % 2 == 0)) continue; float ax = side == 0 ? 450 : side == 1 ? 1950 : side == 2 ? -1050 : -750; if (s.a > ax || s.b < ax || s.c < -750 + 60 && s.ns || s.c > 1950 - 60 && s.ns || !s.ns && (s.c < -1000 || s.c > 420)) continue; var mb = new MB();
                foreach (var g in new[] { -1f, 1f }) { var p0 = SP(s, ax - hw - 1.2f, g * 12.2f, -.4f); var p1 = SP(s, ax + hw + 1.2f, g * 17f, 5.7f); mb.Box(Vector3.Min(p0, p1), Vector3.Max(p0, p1), Mt.Concrete); foreach (var e in new[] { -1f, 1f }) for (int w = 0; w < 5; w++) { float o0 = 12.2f + w * 3.4f; var q0 = SP(s, ax + e * (hw + 1.2f), g * o0, -.4f); var q1 = SP(s, ax + e * (hw + 2.0f), g * (o0 + 3.4f), Mathf.Max(.6f, 6.2f - w * .2f)); mb.Box(Vector3.Min(q0, q1), Vector3.Max(q0, q1), Mt.Concrete); } }
                Lay_(mb, "underpass", Pour.Tall); var r = s.ns ? Vector3.right : Vector3.back; foreach (var e in new[] { -1f, 1f }) texts.Add((Lib.Text3D("CLEARANCE 11'-8\"  (WE MEAN IT)", .55f, new Color(1, .85f, .2f), root, SP(s, ax + e * (hw + .06f), 0, 6.25f), Quaternion.LookRotation(s.ns ? new Vector3(0, 0, -e) : new Vector3(-e, 0, 0))), SP(s, ax, 0)));
            }
            // ramps + big green signs
            foreach (var ic in Map.ramps) for (int dir = -1; dir <= 1; dir += 2) for (int g = -1; g <= 1; g += 2)
            {
                var mb = new MB(); var path = new List<Vector3>(); var right = new List<Vector3>(); float c = Map.LoopS(ic.side, ic.at); for (int i = 0; i <= 30; i++) { float u = Mathf.Lerp(Map.RU0, Map.RU3, i / 30f); Map.LoopAt(c + dir * u, out var p, out var d); var r = Vector3.Cross(Vector3.up, d) * g; p.y = Map.RampH(u) + .012f; path.Add(p + r * Map.RampOff(u)); }
                for (int i = 0; i <= 30; i++) { var d = (path[Mathf.Min(30, i + 1)] - path[Mathf.Max(0, i - 1)]); right.Add(Vector3.Cross(Vector3.up, d.Flat().normalized)); }
                mb.Sweep(path, right, new(-3.2f, 0), new(3.2f, 0), Mt.Asphalt); mb.Sweep(path, right, new(-3.9f, -.9f), new(-3.2f, 0), Mt.Concrete); mb.Sweep(path, right, new(3.2f, 0), new(3.9f, -.9f), Mt.Concrete); var lp = path.GetRange(0, 24); var lr = right.GetRange(0, 24); mb.Sweep(lp, lr, new(-2.9f, .015f), new(-2.75f, .015f), g * dir > 0 ? Mt.White : Mt.Yellow); mb.Sweep(lp, lr, new(2.75f, .015f), new(2.9f, .015f), g * dir > 0 ? Mt.Yellow : Mt.White); Lay_(mb, "ramp", Pour.Flat);
                // carriageway on this side travels +s when g > 0; the exit is before the crossing
                if (g * dir < 0)
                {
                    Map.LoopAt(c + dir * (Map.RU3 + 60), out var sp, out var sd); var travel = sd * (g > 0 ? 1 : -1); float yaw = Quaternion.LookRotation(-travel).eulerAngles.y; if (g > 0) { Put("gantry", sp, yaw); }
                    else { Map.LoopAt(c + dir * (Map.RU3 + 60), out sp, out sd); Put("gantry", sp, yaw); }
                    var rr = Vector3.Cross(Vector3.up, travel); string nm = ic.cross; Tx($"{nm}\nEXIT NOW, JOE", .95f, sp + rr * 6 + Vector3.up * 7.9f - travel * .72f, travel); Tx(Map.HwyName(ic.side) + (ic.side % 2 == 0 ? (travel.x > 0 ? " EAST" : " WEST") : travel.z > 0 ? " NORTH" : " SOUTH") + "\n" + U.Pick(new[] { "Broken Arrow (why?)", "Catoosa: we got a whale", "Sapulpa, probably", "Jenks / Fancy Jenks", "OKC (don't)", "Sand Springs, no springs" }, rnd), .85f, sp - rr * 6 + Vector3.up * 7.9f - travel * .72f, travel);
                    foreach (var (o, tx) in new[] { (-6f, "YOU MISSED IT, JOE"), (6f, "THIS SIDE INTENTIONALLY\nLEFT BLANK") }) texts.Add((Lib.Text3D(tx, o < 0 ? 1.1f : .85f, U.Hex("#17191c"), root, sp + rr * o + Vector3.up * 7.9f + travel * 1.15f, Quaternion.LookRotation(-travel)), sp));
                }
            }
            void Tx(string t, float s, Vector3 p, Vector3 look) => texts.Add((Lib.Text3D(t, s, Color.white, root, p, Quaternion.LookRotation(look)), p));
            string[] bb = { "bb1", "bb2", "bb3", "bb4", "bb5", "bb6" }; int bi = 0; for (float s = 130; s < L; s += 390) { Map.LoopAt(s, out var p, out var d); var r = Vector3.Cross(Vector3.up, d) * (bi % 2 == 0 ? -1 : 1); var q = p + r * 35; if (Map.OnStreet(q.x, q.z, 9) || Map.RiverDist(q.x, q.z, out _) < 90) { s += 40 - 390; bi++; if (bi > 400) break; continue; } q.y = Map.Height(q.x, q.z) - .3f; Put(bb[bi++ % 6], q, Quaternion.LookRotation(d).eulerAngles.y); Reserve(q, 7, 7); }
        }
        static bool NearRamp(Vector3 p) { foreach (var ic in Map.ramps) { Map.LoopAt(Map.LoopS(ic.side, ic.at), out var c, out _); float u = ic.side % 2 == 0 ? Mathf.Abs(p.x - c.x) : Mathf.Abs(p.z - c.z); if (U.FlatDist(p, c) < 240 && u > 128 && u < 208) return true; } return false; }

        // ---- blocks -------------------------------------------------------------------------------------------
        Street StreetOn(bool ns, float c, float from, float to) { foreach (var s in Map.streets) if (s.ns == ns && Mathf.Abs(s.c - c) < 1 && s.a <= from + 1 && s.b >= to - 1) return s; return null; }
        Vector3 Rel(int k, float bx, float bz, float x1, float z1, float along, float depth) => k == 0 ? new(along, 0, bz + depth) : k == 1 ? new(along, 0, z1 - depth) : k == 2 ? new(bx + depth, 0, along) : new(x1 - depth, 0, along);
        void Hubcap(float x, float z) { if (!Free(x - 1, z - 1, x + 1, z + 1) || Mathf.Abs(Map.HwyDist(x, z)) < 40 || Mathf.Abs(Map.Height(x, z)) > .5f) return; hubcaps.Add(new Vector3(x, 0, z)); }
        // ---- landmarks -------------------------------------------------------------------------------------------
        void Landmarks()
        {
            // Joe's yard: shop at the back, gravel lot, fence, treasures
            Lot(186, -72, 278, -9.6f, Mt.Gravel); Put("shop", Map.Shop + new Vector3(-12, .05f, -12), 0); for (float x = 188; x < 277; x += 4) Put("fence", new Vector3(x, .05f, -71.5f), 0); for (float z = -69; z < -14; z += 4) { Put("fence", new Vector3(186.5f, .05f, z), 90); Put("fence", new Vector3(277.5f, .05f, z), 90); }
            for (int i = 0; i < 5; i++) Put("crate", new Vector3(244 + i % 3 * 1.0f, .05f + (i > 2 ? .8f : 0), -64), i * 13); Put("portapotty", new Vector3(272, .05f, -66), 270); Put("sofa", new Vector3(196, .05f, -34), 100); Put("barrel", new Vector3(193.5f, .05f, -36), 0); Put("dumpster", new Vector3(272, .05f, -58), 270); Yard(); if (Game.Christmas) Put("xmastree", new Vector3(221, .05f, -39), 0);
            Lot(204, 9.6f, 252, 62, Mt.Concrete, true); Put("rival", Map.Rival + new Vector3(0, .05f, 8), 180);
            Put("driller", Map.Driller, 0); Lot(920, -372, 968, -309.6f, Mt.Walk); Put("whale", new Vector3(Map.Whale.x, -1.4f, Map.Whale.z + 22), 180); Put("hands", Map.Hands, 0); Put("prayertower", Map.PrayerTower, 0); Lot(340, -1990, 480, -1809.6f, Mt.Walk);
            Lot(1672, 170, 1768, 266, Mt.Gravel); Put("drivein", Map.DriveIn + new Vector3(0, 0, -38), 0); Put("spacecowboy", new Vector3(92, 0, -20), 0); Reserve(new Vector3(92, 0, -20), 5, 5); Put("centeruniverse", Map.Universe, 0);
            Lot(1646, -1340, 1736, -1209.6f, Mt.AsphaltOld, true); Put("warehouse", new Vector3(1690, .05f, -1318), 0); texts.Add((Lib.Text3D("SOONER AUTO AUCTION\nsold as-is. extremely as-is.", 1.5f, U.Hex("#ffd23d"), root, new Vector3(1690, 9.6f, -1307.9f), Quaternion.Euler(0, 180, 0), Lib.fat), Map.Auction));
            Lot(-948, 188, -862, 296, Mt.Dirt); Put("warehouse", new Vector3(-905, .02f, 208), 0); texts.Add((Lib.Text3D("SCRAP DADDY'S\nyour pain, our pile", 1.7f, U.Hex("#ff6a3d"), root, new Vector3(-905, 9.6f, 217.9f), Quaternion.Euler(0, 180, 0), Lib.fat), Map.Scrap));
            foreach (var d in Map.Drops) if (d.name.StartsWith("Wrench")) { bool e = d.yaw == 90; Lot(d.p.x - (e ? 22 : 8.0f), d.p.z - 14, d.p.x + (e ? 8.0f : 22), d.p.z + 14, Mt.Asphalt); Put("repairshop", d.p + new Vector3(e ? -15 : 15, .05f, 0), d.yaw); }
            Put("watertower", new Vector3(1390, 0, -1590), 0); Reserve(new Vector3(1390, 0, -1590), 8, 8); Put("watertower", new Vector3(-560, 0, 380), 0); for (int i = 0; i < 4; i++) { Put("oiltank", new Vector3(-960 + i * 24, 0, -420), 90); Put("refinery", new Vector3(-960 + i * 30, 0, -480 - (i % 2) * 26), i * 90); } Reserve(new Vector3(-920, 0, -460), 62, 60);
            Hubcap(960, -322); Hubcap(2262, 70); Hubcap(-60, 286); Hubcap(1700, 200); hubcaps.Add(new Vector3(-690, Map.Height(-690, -1500), -1500)); hubcaps.Add(new Vector3(Map.Whale.x, .9f, 108)); hubcaps.Add(new Vector3(456, 0, -1938)); hubcaps.Add(new Vector3(-908, 0, -440)); hubcaps.Add(new Vector3(272, 0, -61));
        }
        void Outskirts()
        {
            for (int i = 0; i < 4200; i++) { float x = rnd.R(Map.X0 - 300, Map.X1 + 300), z = rnd.R(Map.Z0 - 300, Map.Z1 + 300); bool city = x > -20 && x < 2115 && z > -1815 && z < 615 || x < 0 && x > -470 && z > -20 && z < 320; if (city || Mathf.Abs(Map.HwyDist(x, z)) < 34 || Map.RiverDist(x, z, out _) < 72 || Map.OnStreet(x, z, 6) || !Free(x - 2, z - 2, x + 2, z + 2)) continue; if (Mathf.PerlinNoise(x * .006f + 9, z * .006f + 4) < .44f) continue; float h = Map.Height(x, z); if (h < -.3f) continue; Put(U.Pick(new[] { "tree1", "tree3", "tree4", "tree6", "tree5", "tree1" }, rnd), new Vector3(x, h - .1f, z), rnd.Next(360), rnd.R(.8f, 1.3f)); }
            for (int i = 0; i < 26; i++) { float x = rnd.R(-1450, 2500), z = i % 2 == 0 ? rnd.R(660, 980) : rnd.R(-2260, -1860); float h = Map.Height(x, z); if (Map.RiverDist(x, z, out _) < 90 || !Free(x - 5, z - 5, x + 5, z + 5)) continue; Put("pumpjack", new Vector3(x, h, z), rnd.Next(360)); Reserve(new Vector3(x, 0, z), 4, 4); }
            for (int i = 0; i < 70; i++) { float x = rnd.R(2160, 2520), z = rnd.R(-1800, 900); if (!Free(x - 2, z - 2, x + 2, z + 2)) continue; Put("haybale", new Vector3(x, Map.Height(x, z), z), rnd.Next(360)); }
        }
        // =====================================================================================================  runtime
        readonly Plane[] pl = new Plane[6]; Vector3 lastCol = new(1e9f, 0, 0); float textT;
        readonly Matrix4x4[] buf = new Matrix4x4[1023];
        public Vector3 focus;
        void LateUpdate()
        {
            var cam = CamRig.Cam; if (!cam || list.Count == 0) return; double t0 = Bench.Now; GeometryUtility.CalculateFrustumPlanes(cam, pl); for (int i = 0; i < 6; i++) { var n = pl[i].normal; pv[i] = new Vector4(n.x, n.y, n.z, pl[i].distance); } var cp = cam.transform.position; drawn = 0; tris = 0; calls = 0;
            float sr = Gfx.Cur.shadow > 0 ? Gfx.Cur.shadow + 14 : -1, lodD = 62 * lodScale, wide = Mathf.Clamp(60 / Mathf.Max(20, cam.fieldOfView), .8f, 2.2f); lodD *= wide; float miniD = lodD * 2.6f + 12; var sun = Sky.I && Sky.I.sun ? Sky.I.sun.transform.forward : Vector3.down;
            // nearest first, so what stands in front saves us painting what is behind it. The order hardly changes from one frame to the next.
            foreach (var c in list) c.d = Mathf.Sqrt(c.b.SqrDistance(cp)); for (int i = 1; i < list.Count; i++) { var c = list[i]; int k = i - 1; if (list[k].d <= c.d) continue; while (k >= 0 && list[k].d > c.d) { list[k + 1] = list[k]; k--; } list[k + 1] = c; }
            foreach (var c in list)
            {
                float d = c.d; if (d > 1700 * drawScale) break; int side = InView(c.b); bool near = d < Mathf.Max(sr, lodD + 10); if (side < 0 && d > sr) continue;
                foreach (var b in c.Every)
                {
                    int cnt = b.m.Count; float range = b.range * (b.range > 1000 ? Mathf.Max(drawScale, .55f) : drawScale) * wide; if (d > range || cnt == 0) continue; if (!near && side > 0 && (d > miniD || d + 190 < miniD || b.mini == b.far)) { Of(b, d > miniD && b.mini != b.far ? 4 : 1).m.AddRange(b.m); continue; }
                    var bs = b.Balls; var hi = Of(b, 0); var lo = Of(b, 1); var tiny = b.mini != b.far ? Of(b, 4) : lo; Acc s0 = null, s1 = null; if (b.shadow && d < sr) { s0 = Of(b, 2); s1 = Of(b, 3); } float r2 = range * range; bool lod = b.far != b.mesh;
                    for (int i = 0; i < cnt; i++)
                    {
                        var q = bs[i]; float x = q.x - cp.x, y = q.y - cp.y, z = q.z - cp.z, dd = x * x + y * y + z * z, r = q.w; if (dd > r2 && dd > (range + r) * (range + r)) continue; var m = b.m[i]; if (m.m11 == 0) continue; float e = Mathf.Sqrt(dd) - r; if (side > 0 || Sees(q)) (e > miniD ? tiny : lod && e > lodD ? lo : hi).m.Add(m);
                        // things behind us still throw shadows into view
                        if (s0 != null && e < sr) { bool far = e > 24; if (far && side <= 0 && !Casts(q, sun, sr)) continue; (far ? s1 : s0).Grow(q, m); }
                    }
                }
            }
            foreach (var kv in acc) for (int k = 0; k < 5; k++)
            {
                var g = kv.Value[k]; if (g == null) continue; kv.Value[k] = null; if (g.m.Count > 0)
                {
                    var b = kv.Key; var mesh = k == 4 ? b.mini : k == 0 || k == 2 ? b.mesh : b.far; bool sh = k is 2 or 3; var rp = new RenderParams(b.mat) { shadowCastingMode = sh ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off, receiveShadows = !sh, worldBounds = sh ? new Bounds((g.lo + g.hi) * .5f, g.hi - g.lo) : new Bounds(cp, Vector3.one * 4000), layer = !sh && b.big ? Lay.Big : Lay.Prop };
                    for (int i = 0; i < g.m.Count; i += 500) { Graphics.RenderMeshInstanced(rp, mesh, 0, g.m, Mathf.Min(500, g.m.Count - i), i); calls++; } if (!sh) drawn += g.m.Count; tris += mesh.GetIndexCount(0) / 3 * g.m.Count; if (tally != null) { var key = b.model + (k == 0 ? "" : k == 1 ? " far" : k == 4 ? " mini" : " shadow"); tally.TryGetValue(key, out var tv); tally[key] = (tv.n + g.m.Count, tv.t + mesh.GetIndexCount(0) / 3 * g.m.Count); } g.m.Clear();
                } pool.Push(g);
            }
            Bench.Took("world", t0); Lod.Tick(); Trim(cp); Pools(cp); textT -= Time.unscaledDeltaTime; if (textT < 0) { textT = .4f; foreach (var t in texts) t.t.gameObject.SetActive((t.p - cp).sqrMagnitude < 230 * 230 * drawScale); }
        }
        /// The first one of these in town. For the test driver.
        public Matrix4x4? Where(string model) { foreach (var c in chunks.Values) if (c.batches.TryGetValue(model, out var b) && b.m.Count > 0) return b.m[0]; return null; }
        /// Dark spots under trees, poles and parked cars, for when there are no shadows.
        public void Blobs(Vector3 cp, List<Matrix4x4> o)
        {
            const float R = 75; foreach (var c in list) { if (c.b.SqrDistance(cp) > R * R || InView(c.b) < 0) continue; foreach (var b in c.Every) { var sp = b.Spots(); if (!b.spots) continue; var bs = b.Balls; for (int i = 0; i < bs.Length; i++) { var q = bs[i]; if (((Vector3)q - cp).sqrMagnitude > R * R || !Sees(q)) continue; if (b.m[i].m11 == 0 || sp[i].m11 == 0) continue; o.Add(sp[i]); if (o.Count > 480) return; } } }
        }
        public int calls; public Dictionary<string, (int n, long t)> tally; readonly Vector4[] pv = new Vector4[6];
        /// 1 entirely in view, 0 partly, -1 out of view
        int InView(Bounds b) { var c = b.center; var e = b.extents; int r = 1; for (int i = 0; i < 6; i++) { var p = pv[i]; float d = p.x * c.x + p.y * c.y + p.z * c.z + p.w, x = Mathf.Abs(p.x) * e.x + Mathf.Abs(p.y) * e.y + Mathf.Abs(p.z) * e.z; if (d < -x) return -1; if (d < x) r = 0; } return r; }
        bool Sees(Vector4 q) { for (int i = 0; i < 6; i++) { var p = pv[i]; if (p.x * q.x + p.y * q.y + p.z * q.z + p.w < -q.w) return false; } return true; }
        bool Casts(Vector4 q, Vector3 sun, float len) { float l = Mathf.Min(len, 40); for (int i = 0; i < 6; i++) { var p = pv[i]; float a = p.x * q.x + p.y * q.y + p.z * q.z + p.w, b = a + (p.x * sun.x + p.y * sun.y + p.z * sun.z) * l; if (Mathf.Max(a, b) < -q.w) return false; } return true; }
        internal class Acc { public readonly List<Matrix4x4> m = new(); public Vector3 lo, hi; public void Grow(Vector4 q, Matrix4x4 x) { var r = new Vector3(q.w, q.w, q.w); Vector3 c = q; if (m.Count == 0) { lo = c - r; hi = c + r; } else { lo = Vector3.Min(lo, c - r); hi = Vector3.Max(hi, c + r); } m.Add(x); } }
        class SameModel : IEqualityComparer<Batch> { public bool Equals(Batch a, Batch b) => a.model == b.model; public int GetHashCode(Batch b) => b.model.GetHashCode(); }
        /// One list per model for each of: near mesh, far mesh, near shadow, far shadow.
        readonly Dictionary<Batch, Acc[]> acc = new(new SameModel()); readonly Stack<Acc> pool = new();
        Acc Of(Batch b, int k) { b.acc ??= Lists(b); return b.acc[k] ??= pool.Count > 0 ? pool.Pop() : new(); }
        Acc[] Lists(Batch b) { if (!acc.TryGetValue(b, out var l)) acc[b] = l = new Acc[5]; return l; }

        void FixedUpdate() { ParkedCars(); if ((focus - lastCol).sqrMagnitude > 20 * 20) Stream(); }
        public void Stream(bool all = false)
        {
            lastCol = focus; foreach (var c in list)
            {
                float d = Mathf.Sqrt(c.b.SqrDistance(focus)); bool on = d < 150; if (c.ground) c.ground.enabled = d < 260; if (on && !c.colliders) { double t0 = Bench.Now; MakeColliders(c); Bench.Took("colliders", t0); } if (c.colliders && d > 420) { Destroy(c.colliders); c.colliders = null; } else if (c.colliders && c.colliders.activeSelf != (d < 190)) c.colliders.SetActive(d < 190);
            }
        }
        void MakeColliders(ChunkData c)
        {
            c.colliders = new GameObject("colliders") { layer = Lay.World }; c.colliders.transform.SetParent(root, false);
            foreach (var b in c.batches.Values)
            {
                if (b.model.StartsWith("pk_")) continue; bool k = knock.Contains(b.model); var boxes = Lib.Cols(b.model); if (k && boxes.Length == 0) boxes = new[] { b.mesh.bounds }; if (boxes.Length == 0) continue;
                for (int i = 0; i < b.m.Count; i++)
                {
                    var m = b.m[i]; if (m.m33 == 0 || m.m00 == 0 && m.m02 == 0) continue; var g = new GameObject(b.model) { layer = k ? Lay.Prop : Lay.World }; g.transform.SetParent(c.colliders.transform, false); g.transform.SetPositionAndRotation(m.GetPosition(), m.rotation); g.transform.localScale = m.lossyScale;
                    foreach (var x in boxes) { var bc = g.AddComponent<BoxCollider>(); bc.center = x.center; bc.size = x.size; bc.isTrigger = k; } if (k || b.model == "trafficlight") { var q = g.AddComponent<Knockable>(); q.batch = b; q.index = i; q.model = b.model; }
                }
            }
        }
        /// Take one landmark away (it is lying down) and put it back.
        readonly Dictionary<string, List<(Batch b, int i, Matrix4x4 m)>> hidden = new();
        public void Hide(string model) { if (hidden.ContainsKey(model)) return; var l = hidden[model] = new(); foreach (var c in list) if (c.batches.TryGetValue(model, out var b)) { for (int i = 0; i < b.m.Count; i++) { l.Add((b, i, b.m[i])); b.m[i] = Matrix4x4.TRS(new Vector3(0, -500, 0), Quaternion.identity, Vector3.zero); } if (c.colliders) { Destroy(c.colliders); c.colliders = null; } } lastCol = new Vector3(1e9f, 0, 0); }
        public void Show(string model) { if (!hidden.Remove(model, out var l)) return; foreach (var (b, i, m) in l) b.m[i] = m; foreach (var c in list) if (c.batches.ContainsKey(model) && c.colliders) { Destroy(c.colliders); c.colliders = null; } lastCol = new Vector3(1e9f, 0, 0); }
        /// Remove loose scenery (guardrails, poles, trees) around a job scene.
        public void Clear(Vector3 p, float r, bool trees = true)
        {
            foreach (var c in list) if (c.b.SqrDistance(p) < r * r) { bool hit = false; foreach (var b in c.batches.Values) { bool ok = knock.Contains(b.model) || b.model.StartsWith("pk_") || b.model.StartsWith("py_") || trees && b.model.StartsWith("tree") || b.model is "utilpole" or "fence"; if (!ok) continue; for (int i = 0; i < b.m.Count; i++) { var q = b.m[i]; if (q.m33 == 0 || q.lossyScale.x == 0) continue; if (U.FlatDist(q.GetPosition(), p) < r) { b.m[i] = Matrix4x4.TRS(new Vector3(0, -500, 0), Quaternion.identity, Vector3.zero); hit = true; } } } if (hit && c.colliders) { Destroy(c.colliders); c.colliders = null; lastCol = new Vector3(1e9f, 0, 0); } }
        }
        /// Turn an instanced prop into a flying physics object.
        public void Knock(Knockable k, Vector3 vel)
        {
            if (!k || k.index < 0) return; var m = k.batch.m[k.index]; k.batch.m[k.index] = Matrix4x4.TRS(new Vector3(0, -500, 0), Quaternion.identity, Vector3.zero); string n = k.model; k.index = -1; Destroy(k.gameObject); if (n == "trafficlight") lamps.RemoveAll(x => (x.m.GetPosition() - m.GetPosition()).sqrMagnitude < .01f);
            var g = new GameObject("knocked " + n) { layer = Lay.Prop }; g.transform.SetPositionAndRotation(m.GetPosition(), m.rotation); g.AddComponent<MeshFilter>().sharedMesh = k.batch.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = k.batch.mat; var b = k.batch.mesh.bounds; var bc = g.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size * .8f;
            if (n == "trafficlight") for (int i = texts.Count - 1; i >= 0; i--) if (U.FlatDist(texts[i].p, m.GetPosition()) < 5) { texts[i].t.transform.SetParent(g.transform, true); texts.RemoveAt(i); }     // its street sign comes down with it
            var rb = g.AddComponent<Rigidbody>(); rb.mass = n == "trafficlight" ? 160 : n is "streetlight" or "tree2" ? 90 : 25; rb.linearVelocity = vel * .8f + Vector3.up * (1.5f + vel.magnitude * .22f); rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 5; Destroy(g, 14); Fx.Dust(m.GetPosition(), 8); Au.At(n is "cone" or "shrub" or "haybale" ? "thud" : "clank", m.GetPosition(), .8f);
            if (n == "hydrant") Fx.Fountain(m.GetPosition()); Game.I?.OnPropHit(n, m.GetPosition());
        }
    }
}
