using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Distance models for things that move: traffic, people, cows. The city does its own in World.
    public class Lod : MonoBehaviour
    {
        struct Part { public MeshFilter f; public MeshRenderer r; public Mesh hi; public bool small; }
        static readonly List<Lod> all = new(); static int turn; Part[] part; int now; public bool keep, apart; float size; MeshRenderer one; MeshFilter oneF; bool oneOn; public bool Whole => oneOn; bool[] was;
        public static Lod Add(GameObject g, float size) { var l = g.AddComponent<Lod>(); l.size = size; var fs = g.GetComponentsInChildren<MeshFilter>(); l.part = new Part[fs.Length]; for (int i = 0; i < fs.Length; i++) { var b = fs[i].sharedMesh ? fs[i].sharedMesh.bounds.size.magnitude : 0; l.part[i] = new Part { f = fs[i], r = fs[i].GetComponent<MeshRenderer>(), hi = fs[i].sharedMesh, small = b < size * .13f }; } all.Add(l); l.Pick(); return l; }
        /// The real mesh of a part, whatever it happens to be wearing from this far away.
        public Mesh Full(MeshFilter f) { if (f == oneF) return null; if (part != null) foreach (var p in part) if (p.f == f) return p.hi; return f.sharedMesh; }
        void OnDestroy() => all.Remove(this);
        /// This part has its own mesh from now on (somebody dented it).
        public void Own(MeshFilter f) { apart = true; Set(0); part = System.Array.FindAll(part, p => p.f != f); }
        public void Mine(MeshFilter f, Mesh m) { foreach (var p in part) if (p.f == f) return; System.Array.Resize(ref part, part.Length + 1); part[^1] = new Part { f = f, r = f.GetComponent<MeshRenderer>(), hi = m }; }
        void Pick() { var c = CamRig.Cam; if (!c || !World.I) return; float d = (transform.position - c.transform.position).magnitude * c.fieldOfView / 60 - size, a = 62 * World.I.lodScale * Mathf.Clamp(size / 4, .45f, 1); Set(keep && d < 40 || d < a ? 0 : d < a * 2.6f + 8 ? 1 : 2); }
        void Set(int k)
        {
            var flat = k == 0 || keep || apart || k == 1 && size < 2.5f ? null : Lib.Flat(name, k == 2); if (k == now && flat == oneOn) return; now = k;
            if (oneOn != (bool)flat)
            {
                oneOn = flat; if (oneOn) { if (!one) { var src = System.Array.Find(part, p => p.r && p.r.sharedMaterial != Lib.glass).r; if (!src) { oneOn = false; apart = true; return; } var g = new GameObject("one piece") { layer = src.gameObject.layer }; g.transform.SetParent(transform, false); oneF = g.AddComponent<MeshFilter>(); one = g.AddComponent<MeshRenderer>(); one.sharedMaterial = src.sharedMaterial; one.shadowCastingMode = src.shadowCastingMode; one.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; one.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; } was = new bool[part.Length]; for (int i = 0; i < part.Length; i++) if (part[i].r) { was[i] = part[i].r.enabled || part[i].small; part[i].r.enabled = false; } }
                else for (int i = 0; i < part.Length && i < was.Length; i++) if (part[i].r) part[i].r.enabled = was[i]; one.enabled = oneOn;
            }
            if (oneOn) { oneF.sharedMesh = flat; return; }
            foreach (var p in part) { if (!p.f) continue; p.f.sharedMesh = k == 0 ? p.hi : Lib.Far(p.hi, k == 2); if (p.small && p.r) p.r.enabled = k == 0; }
        }
        /// A few of them every frame is plenty.
        public static void Tick() { int n = Mathf.Min(all.Count, 6 + all.Count / 8); for (int i = 0; i < n; i++) { turn = (turn + 1) % all.Count; if (all[turn]) all[turn].Pick(); } }
    }
}
