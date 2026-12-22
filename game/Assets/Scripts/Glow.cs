using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// The glow around every light, its streak on a wet road, and rubber left on dry ones. A couple of draw calls, on every graphics level.
    [DefaultExecutionOrder(-4)]
    public class Glow : MonoBehaviour
    {
        class Kind { public Color c; public Material m; public readonly List<Matrix4x4> l = new(); }
        static readonly Kind lamp = K(1, .60f, .25f), head = K(1, .95f, .82f), tail = K(1, .07f, .03f), amber = K(1, .48f, .05f), green = K(.10f, 1, .45f), warn = K(1, .75f, .1f); static readonly Kind[] all = { lamp, head, tail, amber, green, warn };
        static Kind K(float r, float g, float b) => new() { c = new Color(r, g, b) }; static readonly int col = Shader.PropertyToID("_Color");
        Mesh quad; Vector3 cp, fw; Quaternion face; float wet, dark; readonly List<Vector3> near = new(); float nearT; public static Glow I;
        void Awake() => I = this;

        class Spots { public readonly List<Vector3> head = new(), tail = new(), a = new(), b = new(); }
        static readonly Dictionary<string, Spots> spots = new(); static readonly List<Vector2> uv = new(); static readonly List<Vector3> vs = new();
        /// Where are the lights on this thing? The mesh knows: 2 headlights, 3 tail lights, 4 and 5 the beacon.
        static Spots Find(Vehicle v)
        {
            if (spots.TryGetValue(v.def.id, out var s)) return s; s = spots[v.def.id] = new(); var sum = new Dictionary<int, (Vector3 p, int n)>(); var all = new List<(int k, Vector3 p)>(); float zf = -99, zb = 99;
            foreach (var f in v.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh; if (!m || !m.isReadable) continue; m.GetUVs(1, uv); m.GetVertices(vs); if (uv.Count != vs.Count) continue; var x = v.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Count; i++) { int c = Mathf.RoundToInt(uv[i].y); if (c < 2 || c > 5) continue; var p = x.MultiplyPoint3x4(vs[i]); int k = c * 2 + (p.x > 0 ? 1 : 0); all.Add((k, p)); if (c == 2) zf = Mathf.Max(zf, p.z); if (c == 3) zb = Mathf.Min(zb, p.z); }
            }
            foreach (var (k, p) in all) { if (k / 2 == 2 && (p.z < zf - .7f || Mathf.Abs(p.x) < .25f) || k / 2 == 3 && p.z > zb + .7f) continue; sum.TryGetValue(k, out var q); sum[k] = (q.p + p, q.n + 1); }
            foreach (var kv in sum) { var p = kv.Value.p / kv.Value.n; (kv.Key / 2 == 2 ? s.head : kv.Key / 2 == 3 ? s.tail : kv.Key / 2 == 4 ? s.a : s.b).Add(p); } return s;
        }
        void Add(Kind k, Vector3 p, float size, float ground)
        {
            var d = cp - p; float r = d.magnitude; if (r < .6f || k.l.Count > 480 || Vector3.Dot(d, fw) > 0) return; float sz = size * 1.35f * (1 + r * .012f); k.l.Add(Matrix4x4.TRS(p + d / r * Mathf.Min(.35f, r * .3f), face, new Vector3(sz, sz, sz)));
            float h = p.y - ground, H = cp.y - ground; if (wet < .2f || H < .3f || h < .05f || r > 110) return; var g = p - d.Flat() * -1 * (h / (h + H)); g.y = ground + .035f; float len = 1.3f + h * .75f; k.l.Add(Matrix4x4.TRS(g, Quaternion.LookRotation(Vector3.down, d.Flat()), new Vector3(size * .6f, len * 1.8f, 1)));
        }
        /// Christmas at the shop: bulbs along the roof edge and up the tree, taking turns.
        readonly List<Vector3> bulbs = new(); void Strings(float t)
        {
            var o = Map.Shop + new Vector3(-12, .05f, -12); if ((o - cp).sqrMagnitude > 130 * 130) return; if (bulbs.Count == 0) { var b = Lib.PropMesh("shop").bounds; for (int i = 0; i <= 26; i++) bulbs.Add(o + new Vector3(Mathf.Lerp(b.min.x + .3f, b.max.x - .3f, i / 26f), Eave - (i % 2) * .12f, b.max.z + .12f)); var tb = Lib.PropMesh("xmastree").bounds; for (int i = 0; i < 26; i++) { float k = i / 26f, a = i * 2.4f, r = tb.extents.x * (1 - k) * .95f; bulbs.Add(new Vector3(221 + Mathf.Cos(a) * r, .05f + tb.size.y * (.14f + k * .78f), -39 + Mathf.Sin(a) * r)); } }
            for (int i = 0; i < bulbs.Count; i++) if (Mathf.Repeat(t * .7f + i * .37f, 1) > .22f) Add((i % 4) switch { 0 => tail, 1 => green, 2 => warn, _ => lamp }, bulbs[i], .5f, 0);
        }
        const float Eave = 4.3f;
        void LateUpdate()
        {
            var cam = CamRig.Cam; if (Lite.off || !cam || !World.I || !World.I.ready || !Sky.I) return; cp = cam.transform.position; fw = cam.transform.forward; face = cam.transform.rotation; wet = Sky.I.wet; dark = Mathf.Clamp01(Sky.I.night + Sky.I.rain * .35f); foreach (var k in all) k.l.Clear();
            float R = 90 + 160 * Gfx.Cur.draw; bool on = Sky.I.night > .3f; if ((nearT -= Time.unscaledDeltaTime) < 0) { nearT = .5f; near.Clear(); if (on) foreach (var p in World.I.lampPts) if ((p - cp).sqrMagnitude < R * R) near.Add(p); }
            if (on) foreach (var p in near) Add(lamp, p, 3.1f, p.y > 7 ? p.y - 7.6f : 0);
            float t = Time.time; bool s1 = Mathf.Repeat(t * 2.2f, 1) > .5f && Mathf.Repeat(t * 13, 1) > .35f, s2 = Mathf.Repeat(t * 2.2f, 1) <= .5f && Mathf.Repeat(t * 13 + .4f, 1) > .35f;
            foreach (var v in Vehicle.all)
            {
                if (!v || v.dead && !v.strobe) continue; var x = v.transform; var q = x.position - cp; if (q.sqrMagnitude > R * R) continue; bool stop = v.brake > .1f || v.handbrake && v.driven; if (dark < .2f && !v.strobe && !stop) continue; var s = Find(v); float gy = v.GroundY, ahead = Vector3.Dot(x.forward, -q.normalized);
                if (v.head && dark > .2f && ahead > .05f) foreach (var p in s.head) Add(head, x.TransformPoint(p), .5f + 1.1f * ahead, gy);
                if ((v.head && dark > .2f || stop) && ahead < .1f) foreach (var p in s.tail) Add(tail, x.TransformPoint(p), stop ? 1.7f : .8f, gy);
                if (v.strobe) foreach (var p in s1 ? s.a : s2 ? s.b : s.a) if (s1 || s2) Add(amber, x.TransformPoint(p), 2.6f, gy);
            }
            if (Game.Christmas) Strings(t);
            if (Traffic.I) for (int i = 0; i < 3; i++) foreach (var m in Traffic.I.lampM[i]) { var p = m.GetPosition(); if ((p - cp).sqrMagnitude < R * R && Vector3.Dot(m.GetColumn(2), cp - p) > 0) Add(i == 0 ? tail : i == 1 ? warn : green, p, 1.15f, 0); }
            if (!quad) { var w = new Color32(255, 255, 255, 255); quad = new Mesh { name = "glow", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, colors32 = new[] { w, w, w, w }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; }
            float post = Gfx.Cur.lite ? 1 : .7f; foreach (var k in all)
            {
                if (k.l.Count == 0) continue; if (!k.m) { k.m = new Material(Lib.fxAdd) { enableInstancing = true, renderQueue = 3112 }; k.m.SetFloat("_Soft", 2); } float a = (k == amber ? Mathf.Lerp(.55f, .95f, dark) : Mathf.Lerp(.45f, .95f, dark)) * post; var c = k.c * 1.5f; c.a = a; k.m.SetColor(col, c);
                Graphics.RenderMeshInstanced(new RenderParams(k.m) { worldBounds = new Bounds(cp, Vector3.one * 900), layer = Lay.Fx }, quad, 0, k.l, Mathf.Min(k.l.Count, 500));
            }
            if (skidDirty && skid) { skidDirty = false; skid.vertices = sv; skid.colors32 = sc; skid.bounds = new Bounds(cp, Vector3.one * 3000); }
        }

        // ---------------------------------------------------------------- rubber on the road
        const int N = 700; static readonly Vector3[] sv = new Vector3[N * 4]; static readonly Color32[] sc = new Color32[N * 4]; static Mesh skid; static int at; static bool skidDirty; static readonly Dictionary<Wheel, (Vector3 p, Vector3 l, Vector3 r, float t, byte a)> last = new();
        public static void Skid(Wheel w, Vector3 n, Vector3 dir, float k)
        {
            if (!I) return; if (!skid)
            {
                var uv = new Vector2[N * 4]; var tr = new int[N * 6]; for (int i = 0; i < N; i++) { uv[i * 4] = new(.12f, .5f); uv[i * 4 + 1] = new(.88f, .5f); uv[i * 4 + 2] = new(.12f, .5f); uv[i * 4 + 3] = new(.88f, .5f); int a = i * 4, b = i * 6; tr[b] = a; tr[b + 1] = a + 2; tr[b + 2] = a + 1; tr[b + 3] = a + 1; tr[b + 4] = a + 2; tr[b + 5] = a + 3; }
                skid = new Mesh { name = "skid" }; skid.MarkDynamic(); skid.vertices = sv; skid.uv = uv; skid.colors32 = sc; skid.triangles = tr; var g = new GameObject("skid marks") { layer = Lay.Fx }; g.transform.SetParent(I.transform, false); g.AddComponent<MeshFilter>().sharedMesh = skid; g.AddComponent<MeshRenderer>().sharedMaterial = new Material(Lib.fx) { renderQueue = 2985 };
            }
            var p = w.pt + n * .025f; var side = Vector3.Cross(n, dir).normalized * .13f; byte al = (byte)(Mathf.Clamp01(k) * 175); if (last.TryGetValue(w, out var o) && Time.time - o.t < .12f) { float d = (p - o.p).sqrMagnitude; if (d < .12f) { last[w] = (o.p, o.l, o.r, Time.time, o.a); return; } if (d < 4) { int i = at * 4; at = (at + 1) % N; sv[i] = o.l; sv[i + 1] = o.r; sv[i + 2] = p - side; sv[i + 3] = p + side; sc[i] = sc[i + 1] = new Color32(12, 11, 11, o.a); sc[i + 2] = sc[i + 3] = new Color32(12, 11, 11, al); skidDirty = true; } }
            last[w] = (p, p - side, p + side, Time.time, al); if (last.Count > 200) last.Clear();
        }
    }

    /// Tufts of grass around the camera, MEDIUM and up. Grown a few squares at a time, wherever the ground really is grass.
    public class Grass : MonoBehaviour
    {
        const float S = 14; const int Per = 216; class Cell { public Mesh m; public int n; public readonly List<Matrix4x4> at = new(); public System.Random r; } readonly Dictionary<Vector2Int, Cell> cells = new(); readonly List<Vector2Int> old = new(); static MB tuft; static readonly MB patch = new(); static readonly Dictionary<Mesh, Vector2[]> kinds = new();
        static MB Tuft()
        {
            var mb = new MB(); var rnd = new System.Random(5); for (int i = 0; i < 10; i++) { float a = i * 2.4f, r = .05f + .19f * (float)rnd.NextDouble(), h = .13f + .20f * (float)rnd.NextDouble(); var o = new Vector3(Mathf.Cos(a) * r, -.03f, Mathf.Sin(a) * r); var s = new Vector3(-Mathf.Sin(a + .5f), 0, Mathf.Cos(a + .5f)) * .022f; var tip = o * 2.1f + Vector3.up * h; var lo = new Mt("#4d5c2c", .1f); var hi = new Mt(i % 3 == 0 ? "#a39a58" : "#7d8c45", .15f); var n = new Vector3(o.x, 1.5f, o.z).normalized; int k = mb.Vert(o - s, n, lo); mb.Vert(o + s, n, lo); mb.Vert(tip, n, hi); mb.t.AddRange(new[] { k, k + 2, k + 1, k, k + 1, k + 2 }); }
            return mb;
        }
        /// Is this triangle grass? (surface 5)
        public static bool Green(RaycastHit h)
        {
            if (h.collider is not MeshCollider mc || h.triangleIndex < 0) return false; var m = mc.sharedMesh; if (!m || !m.isReadable) return false; if (!kinds.TryGetValue(m, out var k)) { var u = new List<Vector2>(); m.GetUVs(1, u); var t = m.triangles; k = new Vector2[t.Length / 3]; for (int i = 0; i < k.Length; i++) k[i] = u[t[i * 3]]; kinds[m] = k; } return h.triangleIndex < k.Length && Mathf.RoundToInt(k[h.triangleIndex].x) == 5;
        }
        void Drop(Vector2Int k) { if (cells[k].m) Destroy(cells[k].m); cells.Remove(k); }
        void LateUpdate()
        {
            float R = Gfx.Cur.grass; if (R <= 0 || !World.I || !World.I.ready || !CamRig.Cam || Lite.off) { if (cells.Count > 0) { old.Clear(); old.AddRange(cells.Keys); foreach (var k in old) Drop(k); } return; }
            tuft ??= Tuft(); var cam = CamRig.Cam.transform; var cp = cam.position; int cx = Mathf.FloorToInt(cp.x / S), cz = Mathf.FloorToInt(cp.z / S), n = Mathf.CeilToInt(R / S), rays = 160; var f = cam.forward.Flat().normalized; var rp = new RenderParams(Lib.ground) { layer = Lay.Prop, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
            for (int r = 0; r <= n; r++) for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j += Mathf.Abs(i) == r ? 1 : 2 * Mathf.Max(r, 1))
            {
                var k = new Vector2Int(cx + i, cz + j); var c = new Vector3((k.x + .5f) * S, cp.y, (k.y + .5f) * S) - cp; float d = c.magnitude; if (d > R || d > S * 1.5f && Vector3.Dot(c, f) < d * .35f) continue; if (!cells.TryGetValue(k, out var l)) { if (rays <= 0) continue; cells[k] = l = new Cell { r = new System.Random(k.x * 7349 + k.y * 911) }; }
                if (l.n < Per) { if (rays <= 0) continue; int m = Mathf.Min(rays, Per - l.n); rays -= m; Grow(k, l, m); if (l.n < Per) continue; if (l.at.Count > 0) l.m = Knit(l.at); l.at.Clear(); }
                if (l.m) Graphics.RenderMesh(rp, l.m, d > R * .6f ? 1 : 0, Matrix4x4.identity);
            }
            if (cells.Count > 40) { old.Clear(); foreach (var k in cells.Keys) if (Mathf.Abs(k.x - cx) > n + 1 || Mathf.Abs(k.y - cz) > n + 1) old.Add(k); foreach (var k in old) Drop(k); }
        }
        /// One patch, one mesh, sent to the graphics chip once. The first half of it on its own is what you see from further away.
        static Mesh Knit(List<Matrix4x4> at)
        {
            patch.v.Clear(); patch.n.Clear(); patch.c.Clear(); patch.a.Clear(); patch.b.Clear(); patch.t.Clear(); foreach (var m in at) { int k = patch.v.Count; for (int i = 0; i < tuft.v.Count; i++) { patch.v.Add(m.MultiplyPoint3x4(tuft.v[i])); patch.n.Add(m.MultiplyVector(tuft.n[i]).normalized); } patch.c.AddRange(tuft.c); patch.a.AddRange(tuft.a); patch.b.AddRange(tuft.b); foreach (int t in tuft.t) patch.t.Add(t + k); }
            return patch.Packed("grass", (at.Count + 1) / 2 * tuft.t.Count);
        }
        static void Grow(Vector2Int k, Cell l, int many)
        {
            for (int i = 0; i < many; i++) { l.n++; var r = l.r; float x = (k.x + (float)r.NextDouble()) * S, z = (k.y + (float)r.NextDouble()) * S, y = (float)r.NextDouble() * 360, s = .7f + .8f * (float)r.NextDouble(); if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 80, 1 << Lay.World, QueryTriggerInteraction.Ignore) || h.normal.y < .8f || World.I.Bare.Contains(new(Mathf.FloorToInt(x * 2), Mathf.FloorToInt(z * 2))) || !Green(h)) continue; l.at.Add(Matrix4x4.TRS(h.point, Quaternion.Euler(0, y, 0), new Vector3(s, s * (Hash(x, z) > .8f ? 1.7f : 1), s))); }
        }
        static float Hash(float x, float z) => Mathf.Repeat(Mathf.Sin(x * 12.9f + z * 78.2f) * 43758.5f, 1);
        public static void Forget() { kinds.Clear(); }
    }
}
