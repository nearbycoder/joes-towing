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

        public static Material parked, world, house, glass, fx, fxAdd, sky, text;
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
            world = M("World"); house = M("House"); parked = new Material(house) { enableInstancing = true }; parked.SetFloat("_InstTint", 2); glass = M("Glass"); fx = M("Fx"); fxAdd = M("FxAdd"); sky = M("Sky"); text = M("Text");
            fat = Resources.Load<GameRefs>("GameRefs").fat; slim = Resources.Load<GameRefs>("GameRefs").slim; bold = Resources.Load<GameRefs>("GameRefs").bold;
            Shader.SetGlobalTexture("_TowDetail", Resources.Load<GameRefs>("GameRefs").detail);
        }
        public static GameObject Prefab(string path)
        {
            if (!models.TryGetValue(path, out var g)) { g = Resources.Load<GameObject>("Models/" + path); if (!g) Debug.LogError("Missing model " + path); models[path] = g; }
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
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
            return g;
        }
        /// Squash a car (body, wheels, glass) into one mesh so a whole parking lot costs one draw call.
        static Mesh Flatten(GameObject g)
        {
            var mb = new MB(); var gl = new Color32(17, 23, 29, 255); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { var m = f.sharedMesh; int b = mb.v.Count; var x = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; bool glass = f.name is "glass" or "lens"; var v = m.vertices; var n = m.normals; var c = m.colors32; var a = m.uv; var u = m.uv2; for (int i = 0; i < v.Length; i++) { mb.v.Add(x.MultiplyPoint3x4(v[i])); mb.n.Add(x.MultiplyVector(n[i])); mb.c.Add(glass ? gl : c[i]); mb.a.Add(glass ? new Vector2(.95f, .1f) : a[i]); mb.b.Add(glass ? Vector2.zero : u[i]); } foreach (var t in m.triangles) mb.t.Add(b + t); } return mb.Build(g.name);
        }
        /// Cheap distance LOD: snap vertices to a grid and throw away what collapses.
        static readonly Dictionary<Mesh, Mesh> fars = new();
        public static Mesh Far(Mesh m)
        {
            if (fars.TryGetValue(m, out var r)) return r; if (m.triangles.Length < 1500) return fars[m] = m; var v = m.vertices; var n = m.normals; var c = m.colors32; var a = m.uv; var b = m.uv2; var t = m.triangles; float cell = Mathf.Clamp(m.bounds.size.magnitude / 75, .07f, 1.1f); var o = m.bounds.min; var mb = new MB(); var map = new Dictionary<(int, int, int), int>(); var id = new int[v.Length]; var cl = new int[v.Length]; var cells = new Dictionary<int, int>();
            for (int i = 0; i < v.Length; i++) { var q = (v[i] - o) / cell; int k = Mathf.RoundToInt(q.x) * 73856093 ^ Mathf.RoundToInt(q.y) * 19349663 ^ Mathf.RoundToInt(q.z) * 83492791; cl[i] = k; var nn = n[i]; int nk = (Mathf.RoundToInt(nn.x * 1.4f) + 2) * 25 + (Mathf.RoundToInt(nn.y * 1.4f) + 2) * 5 + Mathf.RoundToInt(nn.z * 1.4f) + 2; int ck = c[i].r | c[i].g << 8 | c[i].b << 16; bool pane = b[i].y is > 10.5f and < 12.5f or > 14.5f and < 15.5f; if (pane) ck = i; var key = (k, nk, ck ^ (int)b[i].x * 7919 ^ (int)b[i].y * 104729); if (!map.TryGetValue(key, out int w)) { w = mb.v.Count; map[key] = w; mb.v.Add(v[i]); mb.n.Add(nn); mb.c.Add(c[i]); mb.a.Add(a[i]); mb.b.Add(b[i]); } id[i] = w; }
            for (int i = 0; i < t.Length; i += 3) { int x = cl[t[i]], y = cl[t[i + 1]], z = cl[t[i + 2]]; if (x == y || y == z || x == z) continue; mb.t.Add(id[t[i]]); mb.t.Add(id[t[i + 1]]); mb.t.Add(id[t[i + 2]]); } r = mb.Build(m.name + " far"); r.UploadMeshData(true); return fars[m] = r;
        }
        public static Mesh PropMesh(string n)
        {
            if (!meshes.TryGetValue(n, out var m) && n.StartsWith("pk_")) { m = meshes[n] = Flatten(Prefab(Cars.All[n[3..]].model)); }
            if (!m && !meshes.ContainsKey(n)) { var p = Prefab("World/" + n); m = p ? p.GetComponentInChildren<MeshFilter>().sharedMesh : null; meshes[n] = m; }
            return m;
        }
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
        public Mesh Build(string name = "mb")
        {
            var me = new Mesh { name = name }; if (v.Count > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            me.SetVertices(v); me.SetNormals(n); me.SetColors(c); me.SetUVs(0, a); me.SetUVs(1, b); me.SetTriangles(t, 0); me.RecalculateBounds(); return me;
        }
        public GameObject Spawn(string name, Transform parent, bool collide, bool shadows = false)
        {
            var g = new GameObject(name) { layer = Lay.World }; g.transform.SetParent(parent, false); var me = Build(name);
            g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Lib.world; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collide) g.AddComponent<MeshCollider>().sharedMesh = me; return g;
        }
    }
}
