using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// Measurements: ./dev.sh -test bench (frame cost at Retina size) and -test winch (does pulling on things turn them?).
    public static class Bench
    {
        static Player P => Player.I; static TowTruck T => TowTruck.Cur; static string Env(string k, string d) => Environment.GetEnvironmentVariable(k) ?? d;
        static void Log(string s) => UnityEngine.Debug.Log("INFO " + s);

        // ------------------------------------------------------------------ frame cost
        public static readonly (string n, float x, float z, float yaw, float h)[] At = { ("shop", 236, -14, 180, 11), ("main st", 392, -4, 78, 16), ("downtown", -60, 0, 270, 10), ("suburb", 750, -745, 90, 15), ("highway", 700, 455, 90, 17.5f), ("night", 330, 2, 90, 22) };
        public static IEnumerator Frames(Bot b)
        {
            int w = int.Parse(Env("W", "3472")), h = int.Parse(Env("H", "2170")); GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Save.D.christmas = false; Save.D.story = 99; Game.I.Begin(); yield return null; Talk.Hush(); In.bot = true; Sky.I.frozen = true; Time.captureDeltaTime = 1 / 60f; var cam = CamRig.Cam; cam.enabled = false; if (Env("UI", "1") == "0") Ui.Root.enabled = false;
            foreach (var qx in Env("Q", "0").Split(','))
            {
                var qs = qx.Split(':')[0]; string x = qx.Contains(':') ? qx.Split(':')[1] : ""; Gfx.Pick(int.Parse(qs)); Ablate(x); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a ? a.msaaSampleCount : 1 }; cam.targetTexture = rt; Gfx.Rescale(); Ablate(x); double sum = 0, sumG = 0; int n = 0; string only = Env("ONLY", "");
                foreach (var s in At)
                {
                    if (only != "" && Array.IndexOf(only.Split(','), s.n.Replace(" ", "")) < 0) continue; Sky.I.hour = s.h; Sky.I.Set(s.n == "night" ? Wx.Rain : Wx.Clear, true); if (P.inCar) P.Exit(true); Game.I.SpawnTruck("truck_medium", new Vector3(s.x, Map.Height(s.x, s.z) + .4f + (s.n == "highway" ? 7 : 0), s.z), s.yaw); P.Enter(T.v, true); T.v.strobe = true; CamRig.I.snap = true; for (int i = 0; i < 40; i++) { if (i % 8 == 0) { cam.Render(); } yield return null; } Bot.Still();
                    double cpu = 0, tot = 0; var sw = new Stopwatch(); int N = 60, R = int.Parse(Env("R", "1")); void Sync() => AsyncGPUReadback.Request(rt, 0, 0, 1, 0, 1, 0, 1, TextureFormat.RGBA32).WaitForCompletion(); Sync(); var all = Stopwatch.StartNew(); for (int i = 0; i < N; i++) { b.onLate = () => { sw.Restart(); for (int r = 0; r < R; r++) cam.Render(); cpu += sw.Elapsed.TotalMilliseconds; if (i % 3 == 2) Sync(); }; yield return null; } Sync(); tot = all.Elapsed.TotalMilliseconds / N; b.onLate = null;
                    Log($"bench q{qx} {s.n}: {tot:0.0} ms/frame ({1000 / tot:0} fps) render call {cpu / N:0.0} inst {World.I.drawn} calls {World.I.calls} tris {World.I.tris / 1000}k veh {Vehicle.all.Count}"); sum += tot; n++;
                    if (Env("TALLY", "") != "") { World.I.tally = new(); yield return null; yield return null; var l = new List<string>(); foreach (var kv in World.I.tally) l.Add($"{kv.Value.t,8} {kv.Value.n,4} {kv.Key}"); l.Sort(string.CompareOrdinal); l.Reverse(); World.I.tally = null; foreach (var x1 in l.GetRange(0, Mathf.Min(14, l.Count))) Log("  " + x1); long vt = 0; int vr = 0; var by = new Dictionary<string, (int, long)>(); foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.enabled && GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(cam), r.bounds) && (r.transform.root.name != "World" || (r.bounds.ClosestPoint(cam.transform.position) - cam.transform.position).magnitude < cam.farClipPlane) && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) { vr++; long tt = mf.sharedMesh.GetIndexCount(0) / 3; vt += tt; var key = r.transform.root.name + "/" + (r.gameObject.layer == Lay.World ? r.name : mf.sharedMesh.name); by.TryGetValue(key, out var bv); by[key] = (bv.Item1 + 1, bv.Item2 + tt); } var bl = new List<string>(); foreach (var kv in by) bl.Add($"{kv.Value.Item1,4} {kv.Value.Item2,8} {kv.Key}"); bl.Sort(string.CompareOrdinal); bl.Reverse(); foreach (var x2 in bl.GetRange(0, Mathf.Min(16, bl.Count))) Log("    " + x2); Log($"  other renderers {vr} tris {vt}"); }
                    if (Env("PIC", "") != "") { RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); System.IO.File.WriteAllBytes(Env("SHOTS", ".") + $"/bench_q{qs}_{s.n.Replace(" ", "")}.png", t.EncodeToPNG()); UnityEngine.Object.Destroy(t); }
                }
                Log($"bench q{qx} {w}x{h} MEAN {sum / n:0.0} ms = {1000 * n / sum:0} fps"); cam.targetTexture = null; rt.Release();
            }
        }

        // ------------------------------------------------------------------ stutter while driving across town
        public static readonly Dictionary<string, (double ms, int n, double max)> took = new(); static readonly Stopwatch clock = Stopwatch.StartNew(); public static bool on;
        public static double Now => clock.Elapsed.TotalMilliseconds; public static void Took(string k, double t0) { if (!on) return; double d = Now - t0; took.TryGetValue(k, out var v); took[k] = (v.ms + d, v.n + 1, Math.Max(v.max, d)); }
        public static IEnumerator Hitch(Bot b)
        {
            GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Save.D.christmas = false; Save.D.story = 99; Game.I.Begin(); yield return null; Talk.Hush(); In.bot = true; Sky.I.frozen = true; Sky.I.hour = 11; Sky.I.Set(Wx.Clear, true); Time.captureDeltaTime = 1 / 60f; var cam = CamRig.Cam; cam.enabled = false; Gfx.Pick(int.Parse(Env("Q", "3")));
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; Game.I.SpawnTruck("truck_light", new Vector3(260, .3f, 0), 90); P.Enter(T.v, true); yield return Secs(3); on = true; took.Clear(); b.onLate = () => { double t = Now; cam.Render(); Took("render", t); }; var l = new List<double>(); var path = Map.Route(P.Pos, Map.Drops[3].p, T.transform.forward); int k = 0; double last = Now; int gc0 = GC.CollectionCount(0); long m0 = GC.GetTotalMemory(false);
            for (int i = 0; i < 60 * 45 && k + 1 < path.Count; i++) { while (k + 1 < path.Count && U.FlatDist(path[k], P.Pos) < 9 + T.v.speed * .4f) k++; Autopilot.DriveAt(path[k], 16); if (T.v.speed < 1 && i % 240 == 239) T.Reset(path[k] + Vector3.up * .4f, Quaternion.LookRotation((path[Mathf.Min(k + 1, path.Count - 1)] - path[k]).Flat()).eulerAngles.y); yield return null; double n = Now; l.Add(n - last); last = n; }
            on = false; b.onLate = null; int gcs = GC.CollectionCount(0) - gc0; l.Sort(); double P_(double q) => l[(int)((l.Count - 1) * q)]; double sum = 0; foreach (var x in l) sum += x; Log($"hitch q{Gfx.level} frames {l.Count} mean {sum / l.Count:0.0} median {P_(.5):0.0} p95 {P_(.95):0.0} p99 {P_(.99):0.0} max {l[^1]:0.0} ms, over 16 ms: {l.FindAll(x => x > 16).Count}, over 33: {l.FindAll(x => x > 33).Count}, gcs {gcs} went to {P.Pos}"); foreach (var kv in took) Log($"   {kv.Key}: {kv.Value.n} x {kv.Value.ms / kv.Value.n:0.00} ms, worst {kv.Value.max:0.0}, total {kv.Value.ms:0}"); cam.targetTexture = null;
        }
        static void Ablate(string x)
        {
            var a = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline; if (x.Contains("shadow")) a.shadowDistance = 0; if (x.Contains("msaa")) a.msaaSampleCount = 1; if (x.Contains("half")) a.renderScale *= .5f; if (x.Contains("world")) World.I.enabled = false; else World.I.enabled = true; if (x.Contains("post")) { var c = CamRig.Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); c.renderPostProcessing = false; c.antialiasing = 0; } else CamRig.Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            if (x.Contains("lite")) Shader.EnableKeyword("_TOW_LITE"); foreach (var f in a.rendererDataList[0].rendererFeatures) if (f is TowScreen) { TowScreen.reflect = !x.Contains("ssr"); TowScreen.touch = !x.Contains("touch"); TowScreen.beams = x.Contains("beam") ? 0 : 1; } else f.SetActive(!x.Contains("ssao")); if (x.Contains("blur")) Save.D.blur = false; if (x.Contains("taa")) CamRig.Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().antialiasing = 0; if (x.Contains("fsr")) a.upscalingFilter = UnityEngine.Rendering.Universal.UpscalingFilterSelection.Auto;
        }
        // ------------------------------------------------------------------ the winch
        static IEnumerator Secs(float s) { float t = 0; while (t < s) { t += Time.deltaTime; yield return null; } }
        public static IEnumerator Winch(Bot b)
        {
            GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Save.D.christmas = false; Save.D.story = 99; Save.D.xp = Save.XpFor(20); Game.I.Begin(); yield return null; Talk.Hush(); In.bot = true; Talk.fast = true; Ui.Root.enabled = false; CamRig.Cam.enabled = false; Time.captureDeltaTime = 1 / 40f; Sky.I.frozen = true; Sky.I.hour = 11; Sky.I.Set(Wx.Clear, true);
            var spot = new Vector3(float.Parse(Env("X", "0")), 0, float.Parse(Env("Z", "-9999"))); if (spot.z < -9000) spot = new Vector3(2340, 0, -300); spot.y = Map.Height(spot.x, spot.z); foreach (var kv in new[] { 0 }) { World.I.Clear(spot, 60); World.I.focus = spot; P.Warp(spot, 0); yield return Secs(.3f); }
            var pairs = Env("PAIRS", "truck_regret:sedan,truck_light:pickup,truck_rollback:suv,truck_medium:boxtruck,truck_heavy:semi").Split(','); string what = Env("WHAT", "flip,pivot,drive");
            foreach (var pr in pairs)
            {
                var id = pr.Split(':')[0]; var car = pr.Split(':')[1]; int ok = 0, bad = 0;
                if (what.Contains("flip")) foreach (float roll in new[] { 90f, -90, 180 }) foreach (float yaw in new[] { 0f, 45, 90, 135 }) for (int pt = 0; pt < 3; pt++)
                {   // truck parked tail toward the wreck, wreck lying at an angle; hook front / rear / highest roof strap
                    Traffic.I.ClearAll(); if (P.inCar) P.Exit(true); Game.I.SpawnTruck(id, spot + Vector3.up * .3f, 0); var t = T; var c = Vehicle.Spawn(Cars.All[car], spot + new Vector3(0, 2.2f, -(t.def.cls >= 2 ? 15 : 12)), Quaternion.Euler(0, yaw, roll)); c.dead = true; P.Warp(spot + new Vector3(-6, .3f, 0), 0); yield return Secs(1.6f); var pts = Player.Points(c); string nm; Vector3 lp; if (pt < 2) (nm, lp) = pts[pt]; else { (nm, lp) = pts[0]; float bd = -1; foreach (var (n, l) in pts) if (n.StartsWith("roof")) { float d = (c.transform.TransformPoint(l) - t.lines[0].src.position).magnitude; if (d > bd) { bd = d; nm = n; lp = l; } } }
                    t.Attach(t.lines[0], c, lp, nm); t.v.handbrake = true; float w = 0, up = 0; while (w < 25 && up < .6f && t.lines[0].Attached) { w += Time.deltaTime; if (t.lines[0].Dist > 1.2f || w % 4 < 2) t.Winch(1, Time.deltaTime); up = c.Upright ? up + Time.deltaTime : 0; yield return null; }
                    bool good = c.Upright; if (good) ok++; else { bad++; } if (!good || Env("V", "") != "") Log($"  {(good ? "ok  " : "BAD ")} flip {id} {car} roll {roll} yaw {yaw} by {nm}: {w:0.0}s up {c.transform.up.y:0.00} dist {t.lines[0].Dist:0.0} ten {t.lines[0].tension / t.lines[0].max:0.00}"); UnityEngine.Object.Destroy(c.gameObject); yield return null;
                }
                Log($"flip {id} {car}: {ok} ok, {bad} stuck");
                if (what.Contains("pivot")) foreach (float yaw in new[] { 45f, 90, 135, 180 }) for (int pt = 0; pt < 2; pt++)
                {   // on its wheels, sideways to us: does it swing its hooked end round to face the pull?
                    Traffic.I.ClearAll(); if (P.inCar) P.Exit(true); Game.I.SpawnTruck(id, spot + Vector3.up * .3f, 0); var t = T; var c = Vehicle.Spawn(Cars.All[car], spot + new Vector3(0, .6f, -(t.def.cls >= 2 ? 17 : 13)), Quaternion.Euler(0, yaw, 0)); c.dead = true; P.Warp(spot + new Vector3(-6, .3f, 0), 0); yield return Secs(1); var (nm, lp) = Player.Points(c)[pt]; t.Attach(t.lines[0], c, lp, nm); float Err() => Vector3.Angle((c.transform.forward * (pt == 0 ? 1 : -1)).Flat(), (t.transform.position - c.transform.position).Flat()); float e0 = Err(), w = 0, m = c.transform.position.z; float at20 = -1; while (w < 14 && t.lines[0].Dist > 1.6f) { w += Time.deltaTime; t.Winch(1, Time.deltaTime); if (at20 < 0 && Err() < 20) at20 = w; yield return null; } Log($"pivot {id} {car} yaw {yaw} by {nm}: err {e0:0} -> {Err():0} in {w:0.0}s, under 20 deg at {at20:0.0}s, moved {(c.transform.position.z - m):0.0} m, left {t.lines[0].Dist:0.0} up {c.transform.up.y:0.00}"); UnityEngine.Object.Destroy(c.gameObject); yield return null;
                }
                if (what.Contains("drive")) foreach (int dir in new[] { 1, -1 }) foreach (float yaw in new[] { 0f, 90 })
                {   // cable on, sitting in the cab: can we drive off and steer with a car on the line?
                    Traffic.I.ClearAll(); if (P.inCar) P.Exit(true); Game.I.SpawnTruck(id, spot + Vector3.up * .3f, 0); var t = T; var c = Vehicle.Spawn(Cars.All[car], spot + new Vector3(0, .6f, -(t.def.cls >= 2 ? 15 : 11)), Quaternion.Euler(0, yaw, 0)); c.dead = true; yield return Secs(.6f); var (nm, lp) = Player.Points(c)[0]; t.Attach(t.lines[0], c, lp, nm); P.Enter(t.v, true); yield return Secs(.5f); float a = 0, last = t.transform.eulerAngles.y, w = 0; var p0 = t.v.Pos; var c0 = c.Pos; while (w < 6) { w += Time.deltaTime; In.bMove = new Vector2(dir, t.v.speed < 4 ? .8f : 0); a += Mathf.DeltaAngle(last, t.transform.eulerAngles.y); last = t.transform.eulerAngles.y; yield return null; } In.bMove = Vector2.zero; Log($"drive {id} {car} yaw {yaw} steer {dir}: turned {a:0} deg, truck went {(t.v.Pos - p0).magnitude:0.0} m, car {(c.Pos - c0).magnitude:0.0} m, up {t.transform.up.y:0.00} attached {t.lines[0].Attached}"); UnityEngine.Object.Destroy(c.gameObject); yield return null;
                }
            }
        }
    }
}
