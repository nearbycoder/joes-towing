using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JoesTowing
{
    /// Graphics levels, and the thing that turns them down for you when the machine is having a day.
    public class Gfx : MonoBehaviour
    {
        public class Lv
        {
            public string name; public float pixels, shadow, draw, lod, far; public int msaa, cascades, shadowMap, cars, peds, cast, lamps; public bool full, lite, soft, blobs; public float grass; public string what;
        }
        // pixels: how many million the 3D view may use. The HUD is always drawn sharp.
        public static readonly Lv[] L =
        {
            new() { name = "POTATO", pixels = .5f, msaa = 1, shadow = 0, cascades = 1, shadowMap = 512, draw = .34f, lod = .3f, far = 800, cars = 6, peds = 3, cast = 2, lamps = 0, lite = true, blobs = true, what = "Everything still here, painted with a wide brush. For office laptops and old Chromebooks." },
            new() { name = "LOW", pixels = .95f, msaa = 2, shadow = 42, cascades = 1, shadowMap = 1024, draw = .5f, lod = .45f, far = 1100, cars = 10, peds = 6, cast = 5, lamps = 0, lite = true, what = "Real shadows and sharper edges. For small laptops, tablets and phones." },
            new() { name = "MEDIUM", pixels = 1.9f, msaa = 2, shadow = 80, cascades = 2, shadowMap = 2048, draw = .72f, lod = .7f, far = 1700, cars = 16, peds = 12, cast = 9, lamps = 4, grass = 26, what = "Grass, scanned brick and asphalt, wet roads, shiny paint, glowing lights. For most computers." },
            new() { name = "HIGH", pixels = 3.2f, msaa = 4, shadow = 120, cascades = 3, shadowMap = 2048, draw = .9f, lod = .9f, far = 2600, cars = 22, peds = 18, cast = 13, lamps = 12, full = true, soft = true, grass = 42, what = "Mirrors in the puddles, sunlight in the air, a little motion blur. For gaming computers." },
            new() { name = "ULTRA", pixels = 9f, msaa = 4, shadow = 170, cascades = 4, shadowMap = 4096, draw = 1, lod = 1.3f, far = 2600, cars = 26, peds = 22, cast = 15, lamps = 14, full = true, soft = true, grass = 60, what = "All of that, further away, on every pixel your screen has. For computers with something to prove." },
        };
        public static int level = 2; public static Lv Cur => L[level]; public static float auto = 1; public static bool Auto => Save.D.gfx < 0; static Gfx I; static float acc, slow, fine, holdUp = 12, shown, worst; static int n; public static float fps = 60; static UnityEngine.UI.Text txt; static int sw, sh; static int ceiling = 4; static float settle; public static string Label => $"{fps:0} fps\n{Mathf.RoundToInt(((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale * 100)}% sharp";
        /// The upscaler that looks back in time. A Mac cannot build its shaders for Windows, so there the older one does the enlarging, after the same anti-aliasing.
        static readonly bool Stp = SystemInfo.supportsComputeShaders && Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.LinuxPlayer && Environment.GetEnvironmentVariable("JOE_FSR") == null;
        static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        /// How strong is this machine, by the name on the chip? 0 is a computer drawing in software, 4 is showing off.
        public static int Chip()
        {
            string g = (SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsDeviceVendor).ToLowerInvariant(); bool H(params string[] k) { foreach (var x in k) if (g.Contains(x)) return true; return false; }
            if (H("swiftshader", "llvmpipe", "software", "basic render", "microsoft basic", "virgl", "svga")) return 0; if (H("rtx", "radeon rx", "geforce", "quadro", "apple m")) return 3; if (H("arc", "radeon pro", "nvidia")) return 2;
            if (H("intel")) return H("iris", "xe", "uhd graphics 7") ? 1 : 0; if (H("mali-4", "mali-t", "mali-g3", "mali-g5", "adreno (tm) 3", "adreno (tm) 4", "adreno (tm) 5", "powervr", "videocore", "tegra")) return 0; if (H("radeon")) return 1; if (H("adreno", "mali", "xclipse", "apple gpu")) return 1; return Web ? 1 : 2;
        }
        /// No graphics chip at all: the browser has it switched off, usually.
        public static bool NoChip { get { string g = SystemInfo.graphicsDeviceName.ToLowerInvariant(); return g.Contains("swiftshader") || g.Contains("llvmpipe") || g.Contains("basic render") || g.Contains("software"); } }
        static int start = -1; public static int Start0 { get { if (start >= 0) return start; int c = Chip(); if (Web) c = Mathf.Min(c, SystemInfo.processorCount <= 4 ? 1 : 2); else if (Application.isMobilePlatform) c = 1; else if (SystemInfo.processorCount < 6 || SystemInfo.graphicsMemorySize < 3000) c = Mathf.Min(c, 1); return start = c; } }
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void JoeDpr(float x); [System.Runtime.InteropServices.DllImport("__Internal")] static extern float JoeEdge(int s); public static float Edge(int s) => JoeEdge(s);
#else
        static void JoeDpr(float x) { } public static float Edge(int s) => s == 0 ? Screen.safeArea.xMin / Screen.width : 1 - Screen.safeArea.xMax / Screen.width;
#endif
        public static void Make(GameObject g) { I = g.AddComponent<Gfx>(); g.AddComponent<Lite>(); g.AddComponent<Glow>(); g.AddComponent<Grass>(); Set(Save.D.gfx < 0 ? Mathf.Clamp(Save.D.gfxAuto < 0 ? Start0 : Save.D.gfxAuto, 0, Application.isMobilePlatform ? Start0 + 1 : 4) : Save.D.gfx); }
        /// The player picked one: it stays exactly there.
        public static void Pick(int l) { Save.D.gfx = Mathf.Clamp(l, 0, 4); auto = 1; Set(Save.D.gfx); }
        public static void AutoOn() { Save.D.gfx = -1; Save.D.gfxAuto = -1; ceiling = 4; holdUp = 12; auto = 1; Set(Start0); }
        public static void Set(int l)
        {
            level = Mathf.Clamp(l, 0, 4); var q = Cur; bool full = q.full && !Web && !Application.isMobilePlatform; QualitySettings.SetQualityLevel(full ? 0 : 1, true); if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset a) { a.msaaSampleCount = full ? 1 : q.msaa; a.shadowDistance = Mathf.Max(1, q.shadow); a.supportsHDR = !q.lite; a.maxAdditionalLightsCount = q.lite ? 0 : full ? 8 : 3; a.shadowCascadeCount = q.cascades; a.mainLightShadowmapResolution = q.shadowMap; if (q.cascades == 2) a.cascade2Split = .24f; if (q.cascades == 3) a.cascade3Split = new Vector2(.10f, .34f); if (q.cascades == 4) a.cascade4Split = new Vector3(.07f, .2f, .48f); a.upscalingFilter = full ? Stp ? UpscalingFilterSelection.STP : UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto; }
            if (q.lite) Shader.EnableKeyword("_TOW_LITE"); else Shader.DisableKeyword("_TOW_LITE"); QualitySettings.anisotropicFiltering = level < 1 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable; JoeDpr(level == 0 ? 1 : level == 1 ? 1.25f : 2); Tune(); Frame(); Scale(); slow = fine = 0; acc = n = 0; settle = 1.2f;
        }
        /// Things that live in the scene. Called again when the world is built.
        public static void Tune()
        {
            var q = Cur; if (World.I) { World.I.drawScale = q.draw; World.I.lodScale = q.lod; } if (Sky.I && Sky.I.sun) Sky.I.sun.shadows = q.shadow <= 0 ? LightShadows.None : q.soft ? LightShadows.Soft : LightShadows.Hard; if (Sky.I) Sky.I.Grade(!q.lite, q.full && !Web && !Application.isMobilePlatform); if (Traffic.I) Traffic.I.Limit(q.cars, q.lamps); var c = CamRig.Cam; if (!c) return; c.farClipPlane = q.far; c.allowHDR = !q.lite; var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = !q.lite; d.renderShadows = q.shadow > 0; bool best = q.full && !Web && !Application.isMobilePlatform; d.antialiasing = best ? AntialiasingMode.TemporalAntiAliasing : !q.lite && q.msaa == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None; if (best) { ref var ta = ref d.taaSettings; ta.quality = level == 4 ? TemporalAAQuality.VeryHigh : TemporalAAQuality.High; ta.contrastAdaptiveSharpening = .35f; ta.varianceClampScale = .9f; }
        }
        /// The camera is somewhere else all of a sudden: forget the last picture.
        public static void Cut() { if (CamRig.Cam) CamRig.Cam.GetUniversalAdditionalCameraData().resetHistory = true; if (Sky.I) Sky.I.Cut(); }
        /// Sixty steady frames beat a hundred wobbly ones, and the fans agree.
        public static void Frame()
        {
            if (Application.isMobilePlatform || Web) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = Web ? -1 : 60; return; }
            double hz = Screen.currentResolution.refreshRateRatio.value; int k = Save.D.fps120 ? 1 : Mathf.Clamp((int)Math.Round(hz / 60), 1, 4); QualitySettings.vSyncCount = k; Application.targetFrameRate = -1;
        }
        public static float ScaleFor(float w, float h) => Mathf.Clamp(Mathf.Sqrt(Cur.pixels * 1e6f / Mathf.Max(1, w * h)), .3f, 1) * auto;
        static void Scale() { sw = Screen.width; sh = Screen.height; var c = CamRig.Cam; float w = sw, h = sh; if (Game.Batch && c && c.targetTexture) { w = c.targetTexture.width; h = c.targetTexture.height; } if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset a) { float s = ScaleFor(w, h); if (Mathf.Abs(a.renderScale - s) > .004f) a.renderScale = s; } }
        public static void Rescale() => Scale();

        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (dt > 1) return; acc += dt; n++; worst = Mathf.Max(worst, dt); if (sw != Screen.width || sh != Screen.height) Scale(); if (acc < .5f) return; fps = n / acc; float w = worst; acc = n = 0; worst = 0; if (txt) { txt.gameObject.SetActive(Save.D.showFps); if (Save.D.showFps) txt.text = $"{fps:0} fps   {w * 1000:0} ms   {(Auto ? "auto " : "")}{Cur.name.ToLower()} {Mathf.RoundToInt(((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale * 100)}%"; }
            if (Game.Batch || !Game.I.playing || Game.I.Paused || !Application.isFocused) { slow = fine = 0; return; } if (settle > 0) { settle -= .5f; return; }
            // slow for two seconds: soften the picture a step, then drop a level. Hopeless: drop right now. Fine for a good while: try one step back up.
            float lo = Application.isMobilePlatform ? 42 : 50; if (fps < lo) { slow += .5f * (fps < lo * .5f ? 4 : fps < lo * .75f ? 2 : 1); fine = 0; } else { slow = Mathf.Max(0, slow - .5f); fine = fps > 56 ? fine + .5f : 0; }
            if (!Auto) { if (slow >= 3 && fps < 34) { slow = 0; if (Soften(.62f)) return; } else if (fine > 20 && auto < 1) { fine = 0; auto = Mathf.Min(1, auto + .12f); Scale(); } return; }      // they picked it: only the sharpness gives
            if (slow >= 2)
            {
                slow = 0; if (fine0 > 0 && Time.unscaledTime - fine0 < 14) { holdUp = Mathf.Min(240, holdUp * 3); if (rose) ceiling = Mathf.Max(0, level - 1); } fine0 = 0;
                if (level > 0 && fps < lo * .6f) { auto = .92f; steps = 0; Set(Mathf.Max(0, level - (fps < lo * .35f ? 2 : 1))); Save.D.gfxAuto = level; } else if (Soften(level == 0 ? .52f : .72f)) { } else if (level > 0) { auto = Mathf.Max(auto, .92f); steps = 0; Set(level - 1); Save.D.gfxAuto = level; }
            }
            else if (fine >= holdUp && (auto < 1 || !Game.Driving || Mathf.Abs(Player.I.inCar.speed) < 1) && (auto < 1 || level < Mathf.Min(Start0 + (Application.isMobilePlatform ? 1 : 2), ceiling) && level < (Web ? 3 : 4) && fps > 57)) { fine = 0; fine0 = Time.unscaledTime; rose = auto >= 1; if (auto < 1) { auto = Mathf.Min(1, auto + .1f); Scale(); } else { auto = .8f; Set(level + 1); Save.D.gfxAuto = level; } }
        }
        static float fine0; static bool rose; static int steps; static float before, from, noHelp;
        /// Draw the picture a little softer. When two steps of that made nothing faster, the graphics chip was never the problem: put the sharpness back and leave it alone for a while.
        static bool Soften(float least)
        {
            if (Time.unscaledTime < noHelp) return false; if (steps >= 2) { bool helped = fps > before * 1.1f; steps = 0; if (!helped) { auto = from; noHelp = Time.unscaledTime + 120; Scale(); return false; } }
            if (auto <= least + .01f) return false; if (steps++ == 0) { before = fps; from = auto; } auto -= .1f; Scale(); return true;
        }
        public static void Counter(Transform ui) { txt = Ui.Txt(ui, "", 18, Ui.Yellow, Lib.bold, TextAnchor.UpperCenter, true); txt.rectTransform.At(.5f, 1, 0, -6, 500, 24); txt.gameObject.SetActive(false); }
    }
}
