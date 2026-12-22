using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// What the cheap graphics levels do instead of real lights and shadows: one headlight beam and one beacon the shader knows by heart,
    /// and soft dark spots under everything that touches the ground.
    [DefaultExecutionOrder(-5)]
    public class Lite : MonoBehaviour
    {
        static readonly int lampM = Shader.PropertyToID("_TowLamp"), lampC = Shader.PropertyToID("_TowLampCol"), bcn = Shader.PropertyToID("_TowBeacon"), bcnC = Shader.PropertyToID("_TowBeaconCol"), col = Shader.PropertyToID("_Color");
        public static bool off; static Vector4 lamp, beacon; Mesh quad; Material mat; readonly List<Matrix4x4> m = new(); static readonly Matrix4x4 beam = Matrix4x4.Scale(new Vector3(1 / .95f, 1 / .52f, 1));
        public static void Beam(Vector3 p, Quaternion r, float power) { if (power <= 0) { if (lamp.w > 0) Shader.SetGlobalVector(lampC, lamp = default); return; } Shader.SetGlobalMatrix(lampM, beam * Matrix4x4.TRS(p, r, Vector3.one).inverse); lamp = new Vector4(2.6f, 2.35f, 1.95f, 0) * power; lamp.w = 1 / 62f; Shader.SetGlobalVector(lampC, lamp); }
        public static void Beacon(Vector3 p, float power) { if (power <= 0 && beacon.w == 0) return; beacon = new Vector4(p.x, p.y, p.z, power > 0 ? 1 / 200f : 0); Shader.SetGlobalVector(bcn, beacon); Shader.SetGlobalVector(bcnC, power > 0 ? new Vector4(1, .50f, .07f, 0) * power : Vector4.zero); }

        void LateUpdate()
        {
            if (off || !Gfx.Cur.blobs || !World.I || !World.I.ready || !CamRig.Cam) return; var cp = CamRig.Cam.transform.position; m.Clear(); float sunny = Sky.I ? Mathf.Lerp(.74f, .42f, Mathf.Max(Sky.I.night, Sky.I.cloud * .7f)) : .5f;
            if (!quad) { var w = new Color32(255, 255, 255, 255); quad = new Mesh { name = "blob", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, colors32 = new[] { w, w, w, w }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; mat = new Material(Lib.fx) { enableInstancing = true, renderQueue = 2990 }; mat.SetFloat("_Soft", 3); }
            foreach (var v in Vehicle.all) { if (!v || (v.transform.position - cp).sqrMagnitude > 110 * 110 || !v.Upright) continue; var t = v.transform; var c = v.center; var u = t.TransformPoint(new Vector3(c.x, 0, c.z)); u.y = v.GroundY + .05f; m.Add(Matrix4x4.TRS(u, t.rotation, new Vector3(v.half.x * 1.5f, 1, v.half.z * 1.16f))); }
            foreach (var p in Person.all) if (p && !p.transform.parent && (p.transform.position - cp).sqrMagnitude < 60 * 60 && !(Player.I && Player.I.inCar && p == Player.I.body)) m.Add(Matrix4x4.TRS(p.transform.position + Vector3.up * .035f, Quaternion.identity, new Vector3(.52f, 1, .52f)));
            foreach (var p in Critter.all) if (p && (p.transform.position - cp).sqrMagnitude < 60 * 60) m.Add(Matrix4x4.TRS(p.transform.position + Vector3.up * .035f, p.transform.rotation, new Vector3(p.R * .8f, 1, p.R * 1.6f)));
            World.I.Blobs(cp, m); if (m.Count == 0) return; mat.SetColor(col, new Color(0, 0, 0, sunny)); Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = new Bounds(cp, Vector3.one * 400), layer = Lay.Fx }, quad, 0, m, Mathf.Min(m.Count, 500));
        }
    }
}
