using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// The frame-rate test that runs inside a real browser: play/?bench=2 (0 to 4 picks the graphics level, "a" leaves it on auto).
    /// It stands in six places, drives across town, and writes one "WB" line for each to the console.
    public static class WebBench
    {
        public static string Arg(string k) { var u = Application.absoluteURL ?? ""; int i = u.IndexOf(k + "=", StringComparison.Ordinal); if (i < 1 || u[i - 1] is not ('?' or '&')) return null; i += k.Length + 1; int e = u.IndexOf('&', i); return e < 0 ? u[i..] : u[i..e]; }
        public static bool Wanted => Application.platform == RuntimePlatform.WebGLPlayer && Arg("bench") != null;
        static Player P => Player.I; static TowTruck T => TowTruck.Cur;
        public static IEnumerator Run()
        {
            for (float w = Time.realtimeSinceStartup + 25; !Lib.stocked && Time.realtimeSinceStartup < w;) yield return null; Debug.Log("WB stocked " + Lib.stocked + " at " + Time.realtimeSinceStartup); Save.off = true; string q = Arg("bench"), only = Arg("only"); float secs = float.TryParse(Arg("secs"), out var v) ? v : 3, settle = float.TryParse(Arg("settle"), out var st) ? st : 2; GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Save.D.christmas = false; Save.D.story = 99; Save.Set("trained"); if (q == "a") Gfx.AutoOn(); else Gfx.Pick(int.Parse(q));
            Game.I.Begin(); yield return null; Talk.Hush(); Ablate(Arg("x")); In.bot = true; Sky.I.frozen = true; UnityEngine.Random.InitState(7); float all = 0; int spots = 0;
            foreach (var s in Bench.At)
            {
                if (only != null && Array.IndexOf(only.Split(','), s.n.Replace(" ", "")) < 0) continue; Sky.I.hour = s.h; Sky.I.Set(s.n == "night" ? Wx.Rain : Wx.Clear, true); if (P.inCar) P.Exit(true); Game.I.SpawnTruck("truck_medium", new Vector3(s.x, Map.Height(s.x, s.z) + .4f + (s.n == "highway" ? 7 : 0), s.z), s.yaw); P.Enter(T.v, true); T.v.strobe = true; T.v.handbrake = true; CamRig.I.snap = true; CamRig.I.Behind(s.yaw); float t = 0; while (t < settle) { t += Time.unscaledDeltaTime; yield return null; }
                yield return Measure(s.n, secs, null); all += last; spots++;
            }
            if (only == null || only.Contains("drive"))
            {
                Sky.I.hour = 11; Sky.I.Set(Wx.Clear, true); if (P.inCar) P.Exit(true); Game.I.SpawnTruck("truck_light", new Vector3(260, .3f, 0), 90); P.Enter(T.v, true); yield return new WaitForSeconds(1); var path = Map.Route(P.Pos, Map.Drops[3].p, T.transform.forward); int k = 0;
                yield return Measure("drive", Mathf.Max(secs * 4, 12), () => { while (k + 1 < path.Count && U.FlatDist(path[k], P.Pos) < 9 + T.v.speed * .4f) k++; Autopilot.DriveAt(path[k], 16); });
            }
            if (spots > 0) Debug.Log($"WB done mean {all / spots:0.00} ms = {1000 * spots / all:0.0} fps level {Gfx.level}");
        }
        /// ?x=ui+sky switches things off, to find out what they cost.
        static void Ablate(string x) { if (x == null) return; var c = CamRig.Cam; bool H(string k) => Array.IndexOf(x.Split('+', ' '), k) >= 0; if (H("ui")) Ui.Root.enabled = false; if (H("world")) World.I.enabled = false; if (H("ground")) c.cullingMask &= ~(1 << Lay.World); if (H("sky")) { c.clearFlags = CameraClearFlags.SolidColor; } if (H("cars")) c.cullingMask &= ~(1 << Lay.Vehicle); if (H("people")) c.cullingMask &= ~(1 << Lay.Person); if (H("blobs")) Lite.off = true; if (H("tiny")) ((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale = .15f; if (H("all")) c.enabled = false; var ua = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline; if (H("msaa")) ua.msaaSampleCount = 1; if (H("shadow")) Sky.I.sun.shadows = LightShadows.None; if (H("hard")) Sky.I.sun.shadows = LightShadows.Hard; if (H("casc")) ua.shadowCascadeCount = 1; if (H("post")) { Sky.I.Grade(false, false); } if (H("aniso")) { QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable; } if (H("grass")) Gfx.Cur.grass = 0; if (H("lite")) Shader.EnableKeyword("_TOW_LITE"); }
        static float last;
        static IEnumerator Measure(string n, float secs, Action each)
        {
            Debug.Log("WB begin " + n); var l = new List<float>(); float t = 0; while (t < secs) { each?.Invoke(); yield return null; float d = Time.unscaledDeltaTime; t += d; l.Add(d * 1000); } l.Sort(); float sum = 0; foreach (var x in l) sum += x; last = sum / l.Count;
            Debug.Log($"WB end {n} mean {last:0.00} ms = {1000 / last:0.0} fps p10 {l[(int)((l.Count - 1) * .1f)]:0.00} med {l[l.Count / 2]:0.00} p95 {l[(int)((l.Count - 1) * .95f)]:0.0} max {l[^1]:0.0} calls {World.I.calls} inst {World.I.drawn} tris {World.I.tris / 1000}k veh {Vehicle.all.Count} ppl {Person.all.Count} level {Gfx.level} auto {Gfx.auto:0.00}");
        }
    }
}
