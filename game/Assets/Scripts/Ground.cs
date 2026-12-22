using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// The ground. Streets, lots, hills and road paint are built as hundreds of little pieces, and then all of it is poured into a few big
    /// tiles: a browser spends more time being told about each separate thing than drawing it.
    public partial class World
    {
        enum Pour { Flat, Hill, HillFar, Tall, Paint }
        static float TileOf(Pour k) => k == Pour.Paint ? 128 : k == Pour.Tall ? 260 : 256;
        readonly Dictionary<(Pour, int, int), MB> poured = new(); readonly List<(Renderer near, Renderer far, Bounds b)> hills = new(); readonly List<(Renderer r, Bounds b, float range)> trim = new(); int trimAt, hillAt; Vector3 trimCp;
        void Add(MB m, Pour kind)
        {
            if (m.t.Count == 0) return; Vector3 lo = m.v[m.t[0]], hi = lo; foreach (var i in m.t) { lo = Vector3.Min(lo, m.v[i]); hi = Vector3.Max(hi, m.v[i]); } var c = (lo + hi) / 2; float s = TileOf(kind);
            var k = (kind, Mathf.FloorToInt(c.x / s), Mathf.FloorToInt(c.z / s)); if (!poured.TryGetValue(k, out var o)) poured[k] = o = new MB(); o.Add(m);
        }
        /// Something to stand on, and nothing to look at.
        static MeshCollider Hard(MB m, string name, Transform root) { var g = new GameObject(name) { layer = Lay.World }; g.transform.SetParent(root, false); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = m.Shape(name); return c; }
        void Lay_(MB m, string name, Pour kind) { Hard(m, name, root); Add(m, kind); }
        /// Hands finished tiles to the graphics chip and lets go of them. east: only hills that end before here, because those get no more pieces.
        /// Doing hills as we go instead of all at the end saves a phone a hundred megabytes.
        IEnumerator Set_(System.Func<bool> late, float east = float.MaxValue)
        {
            Renderer Tile(MB m, string n, bool shadow) { var g = new GameObject(n) { layer = Lay.World }; g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m.Packed(n); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Lib.ground; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r; }
            var ready = new List<(Pour k, int x, int z)>(); bool all = east == float.MaxValue; foreach (var k in poured.Keys) if (all || k.Item1 == Pour.Hill && (k.Item2 + 1.6f) * TileOf(Pour.Hill) <= east) ready.Add(k);
            foreach (var k in ready)
            {
                if (k.k == Pour.HillFar || !poured.Remove(k, out var m)) continue; var r = Tile(m, "ground " + k.k, k.k == Pour.Tall); if (k.k == Pour.Paint) trim.Add((r, r.bounds, 330));
                if (k.k == Pour.Hill && poured.Remove((Pour.HillFar, k.x, k.z), out var f)) { var fr = Tile(f, "ground far", false); fr.enabled = false; hills.Add((r, fr, r.bounds)); } if (late()) yield return null;
            }
        }
        /// Ground markings and far hills: look at a few every frame.
        void Trim(Vector3 cp)
        {
            bool jump = (cp - trimCp).sqrMagnitude > 60 * 60; trimCp = cp; // somebody warped: look at everything now
            for (int n = jump ? trim.Count : Mathf.Min(12, trim.Count); n > 0; n--) { trimAt = (trimAt + 1) % trim.Count; var (r, b, g) = trim[trimAt]; bool on = b.SqrDistance(cp) < g * g * drawScale * drawScale; if (r.enabled != on) r.enabled = on; }
            for (int n = jump ? hills.Count : Mathf.Min(3, hills.Count); n > 0; n--) { hillAt = (hillAt + 1) % hills.Count; var h = hills[hillAt]; bool far = Mathf.Sqrt(h.b.SqrDistance(cp)) > 70 + 190 * drawScale; if (h.far.enabled != far) { h.far.enabled = far; h.near.enabled = !far; } }
        }
    }
}
