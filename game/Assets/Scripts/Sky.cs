using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JoesTowing
{
    public enum Wx { Clear, Cloudy, Rain, Storm, Snow, Tornado }

    /// Time of day, weather, sun, fog, reflections and the colour grade.
    public class Sky : MonoBehaviour
    {
        public static Sky I; public float hour = 9; public float dayMinutes = 24; public Wx wx = Wx.Clear; public float wet, cloud, snow, rain, night; public bool frozen; public Light sun; float flash, nextBolt = 5, gripT; Volume vol; ColorAdjustments ca; Bloom bloom; Vignette vig; ParticleSystem rainPs, snowPs; Transform cam; float wxT = 240, gloom = .80f; static float Gloom(Wx w) => w is Wx.Storm or Wx.Tornado ? .55f : w == Wx.Snow ? 1.15f : .80f;
        Color top, hor, ground, sunC;
        static readonly (float h, string top, string hor, string sun, float inten)[] K =
        {
            (0, "#0a142c", "#1f2d4a", "#8fb0ee", .55f), (5, "#0e1a36", "#33344e", "#8fb0ee", .5f), (6.4f, "#35507f", "#f0a06a", "#ffb070", .7f), (8, "#3f7fc4", "#cfd8d6", "#ffe2b8", 1.35f), (12, "#2f74c6", "#b9d3e6", "#fff3dc", 1.75f), (16.5f, "#3a78bd", "#d8d2bd", "#ffdfa8", 1.55f), (18.6f, "#3b4f86", "#ff9a55", "#ff9a50", .95f), (19.8f, "#1c2348", "#8a4c5a", "#b07ab0", .42f), (21, "#0b152e", "#24304e", "#8fb0ee", .55f), (24, "#0a142c", "#1f2d4a", "#8fb0ee", .55f)
        };
        static readonly (float h, Color top, Color hor, Color sun, float inten)[] KC = System.Array.ConvertAll(K, k => (k.h, U.Hex(k.top), U.Hex(k.hor), U.Hex(k.sun), k.inten));
        static readonly int iTop = Id("_SkyTop"), iHor = Id("_SkyHor"), iGnd = Id("_SkyGround"), iSun = Id("_SunCol"), iDir = Id("_SunDir"), iCld = Id("_Clouds"), iStar = Id("_Stars"), iFl = Id("_Flash"), iWet = Id("_TowWet"), iNight = Id("_TowNight"), iSnow = Id("_TowSnow"), iRain = Id("_TowRain"), iTone = Id("_TowTone"), iShade = Id("_TowShade"), iFog = Id("_TowFog"), iBow = Id("_Bow"), iBowD = Id("_BowDir"); float bow; [System.NonSerialized] public float low; ShadowsMidtonesHighlights smh; MotionBlur mb; FilmGrain grain; ChromaticAberration ca2; ScreenSpaceLensFlare flare; int still; static int Id(string n) => Shader.PropertyToID(n);
        public string Clock { get { int h = (int)hour, m = (int)((hour - h) * 60) / 5 * 5; return $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}"; } }
        public bool IsNight => hour < 6 || hour > 19.6f;
        public float Grip => Mathf.Lerp(1, snow > .3f ? .85f : .90f, Mathf.Max(wet, snow));

        void Awake()
        {
            I = this; var g = new GameObject("Sun"); g.transform.SetParent(transform); sun = g.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; RenderSettings.sun = sun; RenderSettings.skybox = Lib.sky; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.ambientMode = AmbientMode.Trilight;
            var v = new GameObject("Grade"); v.transform.SetParent(transform); vol = v.AddComponent<Volume>(); vol.isGlobal = true; var p = vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES); bloom = p.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(.55f); bloom.scatter.Override(.62f); ca = p.Add<ColorAdjustments>(true); ca.saturation.Override(10); ca.contrast.Override(2); ca.postExposure.Override(.35f); vig = p.Add<Vignette>(true); vig.intensity.Override(.16f); vig.smoothness.Override(.6f); smh = p.Add<ShadowsMidtonesHighlights>(true);
            mb = p.Add<MotionBlur>(true); mb.mode.Override(MotionBlurMode.CameraAndObjects); mb.quality.Override(MotionBlurQuality.Medium); mb.clamp.Override(.035f); grain = p.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.response.Override(.8f); ca2 = p.Add<ChromaticAberration>(true); flare = p.Add<ScreenSpaceLensFlare>(true); flare.bloomMip.Override(2); flare.resolution.Override(ScreenSpaceLensFlareResolution.Quarter);
            rainPs = Fx.Precip(transform, false); snowPs = Fx.Precip(transform, true);
        }
        public void Set(Wx w, bool instant = false) { wx = w; wxT = Random.Range(200, 420); if (instant) { Env.Hurry(); Targets(out var c, out var r, out var s); gloom = Gloom(w); cloud = c; rain = r; wet = r > 0 ? 1 : 0; snow = s; if (r == 0) rainPs.Clear(); if (s == 0) snowPs.Clear(); } }
        void Targets(out float c, out float r, out float s) { c = wx switch { Wx.Clear => .08f, Wx.Cloudy => .75f, _ => 1 }; r = wx switch { Wx.Rain => .7f, Wx.Storm => 1, Wx.Tornado => 1, _ => 0 }; s = wx == Wx.Snow ? 1 : 0; }
        public void NextWeather() { if (Game.Christmas && Random.value < .45f) { Set(Wx.Snow); return; } float r = Random.value; Set(r < .5f ? Wx.Clear : r < .68f ? Wx.Cloudy : r < .9f ? Wx.Rain : Wx.Storm); }

        /// Post-processing on or off. The cheap levels do their own colours in the shader.
        public void Grade(bool on, bool rich) { if (vol) vol.enabled = on; bloom.downscale.Override(rich ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter); bloom.maxIterations.Override(rich ? 6 : 4); sun.GetUniversalAdditionalLightData().softShadowQuality = rich ? SoftShadowQuality.Medium : SoftShadowQuality.Low; mb.active = rich && Save.D.blur; grain.active = rich; ca2.active = rich; flare.active = rich; if (rich) { grain.intensity.Override(.16f); ca2.intensity.Override(.035f); flare.intensity.Override(.14f); flare.streaksIntensity.Override(0); } if (on) Lib.Fancy(); Env.Hurry(); }
        /// The camera jumped: there is nothing to blur between here and there.
        public void Cut() => still = 3;
        void Update() { double t0 = Bench.Now; Update_(); Bench.Took("sky", t0); }
        void Update_()
        {
            float dt = Time.deltaTime; if (!frozen) { hour = Mathf.Repeat(hour + dt * 24 / (dayMinutes * 60) * (IsNight ? 1.8f : 1), 24); wxT -= dt; if (wxT < 0) NextWeather(); }
            Targets(out var tc, out var tr, out var ts); cloud = Mathf.MoveTowards(cloud, tc, dt * .04f); rain = Mathf.MoveTowards(rain, tr, dt * .06f); wet = Mathf.MoveTowards(wet, tr > 0 ? 1 : 0, dt * (tr > 0 ? .05f : .012f)); snow = Mathf.MoveTowards(snow, ts, dt * (ts > 0 ? .03f : Game.Christmas && tr == 0 ? .003f : .01f));
            int i = 0; var K = KC; while (i + 2 < K.Length && hour > K[i + 1].h) i++; float t = Mathf.InverseLerp(K[i].h, K[i + 1].h, hour); Color L(Color a, Color b) => Color.Lerp(a, b, t).linear; top = L(K[i].top, K[i + 1].top); hor = L(K[i].hor, K[i + 1].hor); sunC = L(K[i].sun, K[i + 1].sun); float inten = Mathf.Lerp(K[i].inten, K[i + 1].inten, t);
            night = 1 - U.Smooth(5.6f, 7.2f, hour) + U.Smooth(18.3f, 19.9f, hour); float day = 1 - night; gloom = Mathf.MoveTowards(gloom, Gloom(wx), dt * .05f); var grey = Color.Lerp(Color.Lerp(new Color(.030f, .034f, .046f), new Color(.085f, .066f, .072f), snow), new Color(.40f, .44f, .48f) * gloom, day);     /* the town lights up snow clouds from below */ if (wx == Wx.Tornado) grey = Color.Lerp(grey, new Color(.20f, .27f, .16f), .6f * day); top = Color.Lerp(top, grey * .72f, cloud * .92f); hor = Color.Lerp(hor, grey, cloud * .92f); inten *= Mathf.Lerp(1, .32f, cloud);
            if (wx is Wx.Storm or Wx.Tornado && (nextBolt -= dt) < 0) { nextBolt = Random.Range(4, 14); flash = 1; Env.Hurry(); Au.Later("thunder", Random.Range(.4f, 2f), .8f); }
            flash = Mathf.MoveTowards(flash, 0, dt * 3.2f); float fl = flash > .75f || flash is > .3f and < .5f ? flash : flash * .3f; ground = hor * .38f;
            bool moon = hour < 5.8f || hour > 19.9f; float k0 = moon ? Mathf.Repeat(hour - 19.9f, 24) / 9.9f : (hour - 5.8f) / 14.1f, arc = Mathf.Max(0, Mathf.Sin(k0 * Mathf.PI)), az = Mathf.Lerp(moon ? 90 : 80, moon ? 270 : 290, k0), up = moon ? 9 + 6 * arc : 62 * Mathf.Pow(arc, 1.2f) - 2, el = moon ? 48 : up; inten *= U.Smooth(0, .3f, Mathf.Min(Mathf.Abs(hour - 5.8f), Mathf.Abs(hour - 19.9f))); Vector4 disc = Quaternion.Euler(-up, az, 0) * Vector3.forward; disc.w = moon ? 1 : 0; sun.transform.rotation = Quaternion.Euler(Mathf.Max(el, 2), az + 180, 0); sun.color = sunC.gamma; sun.intensity = inten * (moon ? 1 - .8f * cloud : 1) + fl * 1.2f; sun.shadowStrength = Mathf.Lerp(.92f, .55f, cloud);
            Shader.SetGlobalVector(iTop, top); Shader.SetGlobalVector(iHor, hor); Shader.SetGlobalVector(iGnd, ground); Shader.SetGlobalVector(iSun, sunC * Mathf.Clamp01(inten)); Shader.SetGlobalVector(iDir, disc); Shader.SetGlobalFloat(iCld, cloud); Shader.SetGlobalFloat(iStar, Mathf.Clamp01(night * 1.4f - .4f)); Shader.SetGlobalFloat(iFl, fl);
            Shader.SetGlobalFloat(iWet, wet); Shader.SetGlobalFloat(iNight, Mathf.Clamp01(night + cloud * (rain > .1f ? .35f : 0))); Shader.SetGlobalFloat(iSnow, snow); Shader.SetGlobalFloat(iRain, rain);
            var fc = Color.Lerp(hor, top, .18f); RenderSettings.fogColor = fc.gamma; RenderSettings.fogDensity = Mathf.Lerp(.00085f, Mathf.Lerp(.0024f, .0032f, snow), Mathf.Max(rain, snow * cloud)) * (Game.Mobile ? 1.7f : 1);
            // clouds drag their shadows over town, the air glows around a low sun, and there is something to look at after the rain
            float ct = Time.time * .0011f, low = 1 - Mathf.InverseLerp(6, 34, el); this.low = moon ? 0 : low; Shader.SetGlobalVector(iShade, new Vector4(.55f * day * (1 - U.Smooth(.45f, .95f, cloud)), Mathf.Lerp(.56f, .30f, cloud), ct, ct * .6f)); { float m = Game.Mobile ? 1.5f : 1, w = Mathf.Max(rain, snow * cloud); Shader.SetGlobalVector(iFog, new Vector4(Mathf.Lerp(Mathf.Lerp(.00016f, .00040f, low), .0011f, w) * m, Mathf.Pow(Mathf.Lerp(.00060f, Mathf.Lerp(.0021f, .0030f, snow), w) * m, 2), .0045f, moon ? 0 : (.02f + .10f * low) * (1 - .8f * cloud))); }
            Env.Now(hour, cloud, moon ? .5f : Mathf.Max(up, 1), disc, top, hor, ground, sun.color.linear * sun.intensity, Mathf.Max(el, 2), fl, night, snow);
            bow = Mathf.MoveTowards(bow, !moon && wet > .25f && rain < .12f && wx is Wx.Clear or Wx.Cloudy ? Mathf.Clamp01(wet * 1.6f) : 0, dt * .12f); Shader.SetGlobalFloat(iBow, bow * day); { var bd = sun.transform.forward; bd.y = Mathf.Max(bd.y, -.22f); Shader.SetGlobalVector(iBowD, bd.normalized); }
            if (!Gfx.Cur.lite) { smh.shadows.Override(Vector4.Lerp(new Vector4(.94f, .99f, 1.08f, 0), new Vector4(.86f, .95f, 1.16f, 0), night)); smh.highlights.Override(Vector4.Lerp(new Vector4(1.02f, 1, .97f, 0), new Vector4(1.10f, 1, .86f, 0), low * day)); }
            float ex = Mathf.Lerp(.62f, .85f, night) + .30f * this.low; var tint = Color.Lerp(Color.white, new Color(.90f, 1f, .84f), wx == Wx.Tornado ? .8f : 0); if (Gfx.Cur.lite) { var tn = tint * Mathf.Pow(2, ex); tn.a = 1.12f; Shader.SetGlobalVector(iTone, tn); } else { ca.postExposure.value = ex; bloom.intensity.value = Mathf.Lerp(.30f, .75f, night); ca.colorFilter.Override(tint); }
            if (mb.active) { if (still > 0) still--; mb.intensity.value = still > 0 ? 0 : .22f; } { var q = sun.color.linear * sun.intensity; float k = moon ? 0 : (Mathf.Lerp(.0009f, .0042f, this.low) + .0014f * wet * (1 - rain)) * (1 - .85f * cloud); TowScreen.beam = new Vector4(q.r * k, q.g * k, q.b * k, 110); }
            var c = CamRig.Cam; if (!c) return; cam = c.transform; Fx.Follow(rainPs, cam, rain * (Game.Mobile ? 600 : 2000), .4f); Fx.Follow(snowPs, cam, snow * (wx == Wx.Snow ? 1 : 0) * (Game.Mobile ? 220 : 700), 3.6f);
        }
    }
}
