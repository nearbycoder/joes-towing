using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Physics layers. Set up by Editor/Setup.cs.
    public static class Lay
    {
        public const int World = 8, Vehicle = 9, Deck = 10, Prop = 11, Person = 12, Fx = 13, Big = 14;
        public const int GroundMask = 1 << World | 1 << Deck, WalkMask = 1 << World | 1 << Deck | 1 << Vehicle, CamMask = 1 << World;
    }

    public static class U
    {
        public static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static Vector3 Flat(this Vector3 v) { v.y = 0; return v; }
        public static float FlatDist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static T Pick<T>(IList<T> l) => l[UnityEngine.Random.Range(0, l.Count)];
        public static T Pick<T>(IList<T> l, System.Random r) => l[r.Next(l.Count)];
        public static float Damp(float a, float b, float k, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float k, float dt) => Vector3.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        public static float R(this System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        public static string Money(long m) => (m < 0 ? "-$" : "$") + Math.Abs(m).ToString("N0");
        public static void SetLayer(GameObject g, int l) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l; }
        public static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = Find(c, n); if (r) return r; }
            return null;
        }
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
    }

    /// Asset access. Everything lives in Resources and is looked up by name.
    public static class Lib
    {
        [Serializable] class Box { public float[] c, s; }
        [Serializable] class Boxes { public Box[] boxes; }

        public static Material parked, world, house, leaf, ground, glass, water, fx, fxAdd, sky, text;
        public static Font fat, slim, bold;
        static readonly Dictionary<string, GameObject> models = new();
        static readonly Dictionary<string, Mesh> meshes = new();
        static readonly Dictionary<string, Bounds[]> cols = new();
        static readonly Dictionary<string, AudioClip> clips = new();
        static readonly Dictionary<string, Sprite> faces = new();

        public static void Init()
        {
            if (world) return;
            Material M(string n) => Resources.Load<Material>("Mats/" + n);
            world = M("World"); house = M("House"); leaf = M("Leaf"); ground = M("Ground"); parked = new Material(house) { enableInstancing = true }; parked.SetFloat("_InstTint", 2); glass = M("Glass"); water = M("Water"); fx = M("Fx"); fxAdd = M("FxAdd"); sky = M("Sky"); text = M("Text");
            fat = Resources.Load<GameRefs>("GameRefs").fat; slim = Resources.Load<GameRefs>("GameRefs").slim; bold = Resources.Load<GameRefs>("GameRefs").bold;
            var gr = Resources.Load<GameRefs>("GameRefs"); Shader.SetGlobalTexture("_TowNoise", gr.noise); Shader.SetGlobalTexture("_TowSky", gr.sky); Shader.SetGlobalTexture("_TowLite", gr.lite); Shader.SetGlobalTexture("_TowLeaf", gr.leaf); Shader.SetGlobalTexture("_TowCloud", gr.cloud); Shader.SetGlobalVector("_TowTone", new Vector4(1.25f, 1.25f, 1.25f, 1.12f));
        }
        static bool pbr;
        /// The scanned materials are big. Computers that never use them never load them.
        public static void Fancy() { if (pbr) return; pbr = true; foreach (var (n, f) in new[] { ("_TowColor", "Pbr/Color"), ("_TowSurface", "Pbr/Surface") }) { var t = Resources.Load<Texture2DArray>(f); if (Application.platform == RuntimePlatform.WebGLPlayer || Application.isMobilePlatform) t.anisoLevel = 3; Shader.SetGlobalTexture(n, t); } }
        /// Unpacks people, cars, sounds and faces one at a time while nobody is driving yet. Doing it when the first cow walks on would cost a visible hiccup.
        public static bool stocked; public static System.Collections.IEnumerator Stock()
        {
            var t = Resources.Load<TextAsset>("stock"); if (!t) yield break; foreach (var s in t.text.Split('\n'))
            {
                if (s.Length < 3) continue; int k = s.LastIndexOf('/'); string n = s[(k + 1)..], d = s[..k]; if (d == "Audio" ? clips.ContainsKey(n) : d == "Portraits" ? faces.ContainsKey(n) : models.ContainsKey(s[7..])) continue;
                if (Game.I.playing) yield return new WaitForSecondsRealtime(.5f); var q = d == "Audio" ? Resources.LoadAsync<AudioClip>(s) : d == "Portraits" ? Resources.LoadAsync<Sprite>(s) : Resources.LoadAsync<GameObject>(s); yield return q; if (d == "Audio") Clip(n); else if (d == "Portraits") Face(n); else Prefab(s[7..]); yield return null;
            }
            stocked = true;
        }
        public static GameObject Prefab(string path)
        {
            if (!models.TryGetValue(path, out var g)) { g = Resources.Load<GameObject>("Models/" + path); if (!g) Debug.LogError("Missing model " + path); models[path] = g; var fs = g ? g.GetComponent<Fars>() : null; if (fs) foreach (var s in fs.sets) { leafKind[s.near] = (s.card, s.soft); fars[(s.near, false)] = s.far ? s.far : s.near; fars[(s.near, true)] = s.mini ? s.mini : s.far ? s.far : s.near; } if (fs && fs.flatFar) flats[path] = (fs.flatFar, fs.flatMini ? fs.flatMini : fs.flatFar); }
            return g;
        }
        /// Instantiate a model with the shared shader; returns the material instance so callers can repaint it.
        public static GameObject Spawn(string path, Material mat, Transform parent = null, bool shadows = true)
        {
            var g = UnityEngine.Object.Instantiate(Prefab(path), parent, false); g.name = path;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
            {
                bool gl = r.name == "glass" || r.name == "lens"; r.sharedMaterial = gl ? glass : mat;
                r.shadowCastingMode = shadows && !gl ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;     // there is one reflection for all of Tulsa: Sky hands it out
            }
            return g;
        }
        /// Squash a car (body, wheels, glass) into one mesh so a whole parking lot costs one draw call.
        public static Mesh Flatten(GameObject g, Func<Mesh, Mesh> pick = null)
        {
            var mb = new MB(); var gl = new Color32(17, 23, 29, 255); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { var m = pick == null ? f.sharedMesh : pick(f.sharedMesh); if (!m) continue; int b = mb.v.Count; var x = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; bool glass = f.name is "glass" or "lens"; var v = m.vertices; var n = m.normals; var c = m.colors32; var a = m.uv; var u = m.uv2; for (int i = 0; i < v.Length; i++) { mb.v.Add(x.MultiplyPoint3x4(v[i])); mb.n.Add(x.MultiplyVector(n[i])); mb.c.Add(glass ? gl : c[i]); mb.a.Add(glass ? new Vector2(.95f, .1f) : a[i]); mb.b.Add(glass ? Vector2.zero : u[i]); } foreach (var t in m.triangles) mb.t.Add(b + t); } return pick == null ? mb.Packed(g.name) : mb.Build(g.name);
        }
        /// Cheap distance LOD: snap vertices to a grid and throw away what collapses. mini = for things that are a few dozen pixels tall.
        static readonly Dictionary<(Mesh, bool), Mesh> fars = new();
        static readonly Dictionary<string, (Mesh far, Mesh mini)> flats = new();
        /// A whole car or person as one mesh, for when it is too far away to see anything move.
        public static Mesh Flat(string path, bool mini) => flats.TryGetValue(path, out var f) ? mini ? f.mini : f.far : null;
        public static void ForgetFars() => fars.Clear();
        public static int made; public static double madeMs;
        public static Mesh Far(Mesh m, bool mini = false) { if (fars.TryGetValue((m, mini), out var r)) return r; var sw = System.Diagnostics.Stopwatch.StartNew(); r = Simpler(m, mini); made++; madeMs += sw.Elapsed.TotalMilliseconds; return r; }
        static Mesh Simpler(Mesh m, bool mini)
        {
            if (fars.TryGetValue((m, mini), out var r)) return r; var t = m.triangles; if (t.Length < (mini ? 400 : 1500)) return fars[(m, mini)] = m; var v = m.vertices; var n = m.normals; var c = m.colors32; var a = m.uv; var b = m.uv2; float size = m.bounds.size.magnitude, cell = mini ? Mathf.Clamp(size / 26, Mathf.Min(.16f, size / 9), 2.2f) : Mathf.Clamp(size / 75, Mathf.Min(.07f, size / 14), 1.1f); var o = m.bounds.min; var mb = new MB(); var map = new Dictionary<(int, int, int), int>(); var spot = new Dictionary<(int, int), Vector3>(); /* all of one piece that lands in one cell meets in one point: no cracks */ var id = new int[v.Length]; var cl = new int[v.Length];
            // small loose pieces, like the letters on a sign, keep more of their corners or nobody can read them. Sprays of leaves: fewer and bigger.
            var up = new int[v.Length]; var at = new Dictionary<Vector3, int>(v.Length); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; } bool Card(int i) => b[i].y is > 14.5f and < 15.5f; for (int i = 0; i < v.Length; i++) up[i] = Card(i) ? i : at.TryGetValue(v[i], out int w0) ? w0 : at[v[i]] = i; for (int i = 0; i < t.Length; i += 3) { int x = Root(t[i]); up[Root(t[i + 1])] = x; up[Root(t[i + 2])] = x; }
            var lo = new Dictionary<int, (Vector3 a, Vector3 b)>(); for (int i = 0; i < v.Length; i++) { int r0 = Root(i); lo[r0] = lo.TryGetValue(r0, out var bb) ? (Vector3.Min(bb.a, v[i]), Vector3.Max(bb.b, v[i])) : (v[i], v[i]); } var fine = new HashSet<int>(); var gone = new HashSet<int>(); int card = 0; foreach (var kv in lo) { if (Card(kv.Key)) { if (mini && card++ % 3 != 0) gone.Add(kv.Key); continue; } var sz = kv.Value.b - kv.Value.a; float big = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z)), mn = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z)); if (!mini && big > cell * .9f && big < Mathf.Max(cell * 12, 2.4f) && mn < .13f && sz.y > .22f) fine.Add(kv.Key); else if (mn < .06f && big < cell * (mini ? 3.2f : 2.6f) && sz.y > .04f) gone.Add(kv.Key); }
            for (int i = 0; i < v.Length; i++) { int rt = Root(i); if (Card(i)) { cl[i] = i; if (gone.Contains(rt)) { id[i] = -1; continue; } id[i] = mb.v.Count; var bb = lo[rt]; var mid = (bb.a + bb.b) * .5f; mb.v.Add(mini ? mid + (v[i] - mid) * 1.62f : v[i]); mb.n.Add(n[i]); mb.c.Add(c[i]); mb.a.Add(a[i]); mb.b.Add(b[i]); continue; } if (fine.Contains(rt)) { cl[i] = i; id[i] = mb.v.Count; mb.v.Add(v[i]); mb.n.Add(n[i]); mb.c.Add(c[i]); mb.a.Add(a[i]); mb.b.Add(b[i]); continue; } if (gone.Contains(rt)) { cl[i] = i; id[i] = -1; continue; } float cs = cell; var q = (v[i] - o) / cs; int k = Mathf.RoundToInt(q.x) * 73856093 ^ Mathf.RoundToInt(q.y) * 19349663 ^ Mathf.RoundToInt(q.z) * 83492791; cl[i] = k; var nn = n[i]; int nk = (Mathf.RoundToInt(nn.x * 1.4f) + 2) * 25 + (Mathf.RoundToInt(nn.y * 1.4f) + 2) * 5 + Mathf.RoundToInt(nn.z * 1.4f) + 2; int ck = c[i].r | c[i].g << 8 | c[i].b << 16; bool pane = b[i].y is > 10.5f and < 12.5f; if (pane) ck = i; var key = (k, nk, ck ^ (int)b[i].x * 7919 ^ (int)b[i].y * 104729); if (!map.TryGetValue(key, out int w)) { w = mb.v.Count; map[key] = w; var pk = (k, rt); if (!spot.TryGetValue(pk, out var sp)) spot[pk] = sp = v[i]; mb.v.Add(sp); mb.n.Add(nn); mb.c.Add(c[i]); mb.a.Add(a[i]); mb.b.Add(b[i]); } id[i] = w; }
            for (int i = 0; i < t.Length; i += 3) { if (id[t[i]] < 0) continue; int x = cl[t[i]], y = cl[t[i + 1]], z = cl[t[i + 2]]; if (x == y || y == z || x == z) continue; mb.t.Add(id[t[i]]); mb.t.Add(id[t[i + 1]]); mb.t.Add(id[t[i + 2]]); } if (mb.t.Count == 0 || mb.t.Count > t.Length * .85f) return fars[(m, mini)] = mini ? Far(m) : m; r = mb.Build(m.name + (mini ? " mini" : " far")); r.UploadMeshData(false); return fars[(m, mini)] = r;
        }
        public static Mesh PropMesh(string n)
        {
            if (!meshes.TryGetValue(n, out var m) && n.StartsWith("pk_")) { var pf = Prefab(Cars.All[n[3..]].model); m = meshes[n] = Flatten(pf); if (pf.TryGetComponent<Fars>(out var fs) && fs.flatFar) { fars[(m, false)] = fs.flatFar; fars[(m, true)] = fs.flatMini ? fs.flatMini : fs.flatFar; } }
            if (!m && !meshes.ContainsKey(n)) { var p = Prefab("World/" + n); m = p ? p.GetComponentInChildren<MeshFilter>().sharedMesh : null; meshes[n] = m; }
            return m;
        }
        /// Does this mesh have leaves that need cutting out? Everything else is solid, and solid things are a lot cheaper.
        static readonly Dictionary<Mesh, (bool card, bool soft)> leafKind = new(); public static bool Leafy(Mesh m, bool any) => leafKind.TryGetValue(m, out var k) && (k.card || any && k.soft);
        public static Bounds[] Cols(string n)
        {
            if (cols.TryGetValue(n, out var b)) return b;
            var t = Resources.Load<TextAsset>("Colliders/" + n); var l = new List<Bounds>();
            if (t) foreach (var x in JsonUtility.FromJson<Boxes>(t.text).boxes) l.Add(new Bounds(new Vector3(x.c[0], x.c[1], x.c[2]), new Vector3(x.s[0], x.s[1], x.s[2])));
            return cols[n] = l.ToArray();
        }
        public static AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); return c; }
        public static Sprite Face(string n) { if (!faces.TryGetValue(n, out var c)) faces[n] = c = Resources.Load<Sprite>("Portraits/" + n); return c; }
        public static TextMesh Text3D(string s, float size, Color c, Transform parent, Vector3 pos, Quaternion rot, Font f = null)
        {
            f ??= bold; var g = new GameObject("text"); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(pos, rot);
            var t = g.AddComponent<TextMesh>(); t.font = f; t.fontSize = 64; t.characterSize = size * .16f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c; t.text = s;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = FontMat(f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t;
        }
        static readonly Dictionary<Font, Material> fontMats = new();
        static Material FontMat(Font f) { if (!fontMats.TryGetValue(f, out var m) || !m) { m = new Material(text) { mainTexture = f.material.mainTexture }; fontMats[f] = m; Font.textureRebuilt += x => { if (x == f && m) m.mainTexture = f.material.mainTexture; }; } return m; }
    }

    /// A palette entry, the C# mirror of blender/lib.py.
    public struct Mt
    {
        public Color32 c; public float smooth, metal, surf, code;
        public Mt(string hex, float smooth = .2f, float surf = 0, float metal = 0, float code = 0) { c = U.Hex(hex); this.smooth = smooth; this.metal = metal; this.surf = surf; this.code = code; }
        public static readonly Mt Asphalt = new("#46474a", .22f, 4), AsphaltOld = new("#5b5b5a", .18f, 4), Concrete = new("#a5a299", .2f, 3), Walk = new("#b5b1a6", .2f, 3), Curb = new("#8f8c84", .2f, 3), White = new("#e8e6df", .35f, 0), Yellow = new("#e9ab22", .35f, 0),
            Grass = new("#6f7647", .08f, 5), Dirt = new("#7d5038", .08f, 13), Mud = new("#6b4630", .5f, 13), Bed = new("#8a6a4c", .15f, 13), Barrier = new("#b9b5aa", .2f, 3), Steel = new("#8f959a", .55f, 8, .8f), Black = new("#1b1c1f", .3f), Gravel = new("#8d857a", .1f, 13), Water = new("#3f5f62", .96f, 0, .05f), Lawn = new("#62753f", .08f, 5);
    }

    /// Minimal mesh builder that writes the TowWorld vertex format.
    public class MB
    {
        public readonly List<Vector3> v = new(), n = new(); public readonly List<Color32> c = new(); public readonly List<Vector2> a = new(), b = new(); public readonly List<int> t = new();
        public int Vert(Vector3 p, Vector3 nn, in Mt m) { v.Add(p); n.Add(nn); c.Add(m.c); a.Add(new Vector2(m.smooth, m.metal)); b.Add(new Vector2(m.surf, m.code)); return v.Count - 1; }
        /// Clockwise when seen from the visible side.
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, in Mt m)
        {
            var nn = Vector3.Cross(p1 - p0, p2 - p0).normalized; if (nn == Vector3.zero) nn = Vector3.Cross(p2 - p0, p3 - p0).normalized;
            int i = Vert(p0, nn, m); Vert(p1, nn, m); Vert(p2, nn, m); Vert(p3, nn, m); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
        /// Quad whose first edge uses one material and second edge another.
        public void Blend(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, in Mt m, in Mt q) { int i = Vert(p0, Vector3.up, m); Vert(p1, Vector3.up, m); Vert(p2, Vector3.up, q); Vert(p3, Vector3.up, q); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        /// Flat rectangle on the ground.
        public void Rect(float x0, float z0, float x1, float z1, float y, in Mt m) => Quad(U.V(x0, y, z0), U.V(x0, y, z1), U.V(x1, y, z1), U.V(x1, y, z0), m);
        public void Box(Vector3 mn, Vector3 mx, in Mt m, bool bottom = false)
        {
            Vector3 P(int i) => U.V((i & 1) > 0 ? mx.x : mn.x, (i & 2) > 0 ? mx.y : mn.y, (i & 4) > 0 ? mx.z : mn.z);
            Quad(P(2), P(6), P(7), P(3), m); Quad(P(0), P(2), P(3), P(1), m); Quad(P(5), P(7), P(6), P(4), m); Quad(P(4), P(6), P(2), P(0), m); Quad(P(1), P(3), P(7), P(5), m); if (bottom) Quad(P(1), P(5), P(4), P(0), m);
        }
        /// Sweep a cross-section along a path. prof: x = offset to the right, y = height.
        public void Sweep(IList<Vector3> path, IList<Vector3> right, Vector2 p, Vector2 q, in Mt m)
        {
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vector3 A(int k, Vector2 o) => path[k] + right[k] * o.x + Vector3.up * o.y;
                Quad(A(i, p), A(i + 1, p), A(i + 1, q), A(i, q), m);
            }
        }
        /// Pour another one into this one, leaving behind the points it does not use.
        public void Add(MB o)
        {
            int need = o.v.Count; if (ids.Length < need) ids = new int[need * 2]; else System.Array.Clear(ids, 0, need); var id = ids; foreach (int i in o.t) { if (id[i] == 0) { v.Add(o.v[i]); n.Add(o.n[i]); c.Add(o.c[i]); a.Add(o.a[i]); b.Add(o.b[i]); id[i] = v.Count; } t.Add(id[i] - 1); }
        }
        // The same scrap paper every time. In a browser nothing is thrown away until the frame is over, and the whole street map is a lot of paper.
        static int[] ids = new int[4096]; static readonly MB scrap = new(); void Clear() { v.Clear(); n.Clear(); c.Clear(); a.Clear(); b.Clear(); t.Clear(); }
        /// Only the shape, for the physics, and what it is made of.
        public Mesh Shape(string name) { var o = scrap; o.Clear(); o.Add(this); var m = new Mesh { name = name }; if (o.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(o.v); m.SetUVs(1, o.b); m.SetTriangles(o.t, 0); return m; }
        struct Slim { public Vector3 p; public short nx, ny, nz, nw; public Color32 c; public ushort u0, v0, u1, v1; }
        /// 32 bytes a point instead of 44, and gone from main memory once the graphics chip has it.
        public Mesh Packed(string name, int first = 0)
        {
            var d = new Unity.Collections.NativeArray<Slim>(v.Count, Unity.Collections.Allocator.Persistent, Unity.Collections.NativeArrayOptions.UninitializedMemory); short S(float x) => (short)Mathf.RoundToInt(Mathf.Clamp(x, -1, 1) * 32767); ushort H(float x) => Mathf.FloatToHalf(x);
            for (int i = 0; i < v.Count; i++) d[i] = new Slim { p = v[i], nx = S(n[i].x), ny = S(n[i].y), nz = S(n[i].z), c = c[i], u0 = H(a[i].x), v0 = H(a[i].y), u1 = H(b[i].x), v1 = H(b[i].y) };
            var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; UnityEngine.Rendering.VertexAttributeDescriptor D(UnityEngine.Rendering.VertexAttribute at, UnityEngine.Rendering.VertexAttributeFormat f, int k) => new(at, f, k);
            m.SetVertexBufferParams(v.Count, D(UnityEngine.Rendering.VertexAttribute.Position, UnityEngine.Rendering.VertexAttributeFormat.Float32, 3), D(UnityEngine.Rendering.VertexAttribute.Normal, UnityEngine.Rendering.VertexAttributeFormat.SNorm16, 4), D(UnityEngine.Rendering.VertexAttribute.Color, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4), D(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float16, 2), D(UnityEngine.Rendering.VertexAttribute.TexCoord1, UnityEngine.Rendering.VertexAttributeFormat.Float16, 2));
            m.SetVertexBufferData(d, 0, 0, v.Count); m.SetTriangles(t, 0); if (first > 0) { m.subMeshCount = 2; m.SetSubMesh(1, new UnityEngine.Rendering.SubMeshDescriptor(0, first)); } m.RecalculateBounds(); m.UploadMeshData(true); d.Dispose(); return m;
        }
        public Mesh Build(string name = "mb")
        {
            var me = new Mesh { name = name }; if (v.Count > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            me.SetVertices(v); me.SetNormals(n); me.SetColors(c); me.SetUVs(0, a); me.SetUVs(1, b); me.SetTriangles(t, 0); me.RecalculateBounds(); return me;
        }
        public GameObject Spawn(string name, Transform parent, bool collide, bool shadows = false)
        {
            var g = new GameObject(name) { layer = Lay.World }; g.transform.SetParent(parent, false); var me = Build(name);
            g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Lib.ground; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collide) g.AddComponent<MeshCollider>().sharedMesh = me; return g;
        }
    }
}
