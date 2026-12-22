using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Particles, cables and floating text. One pooled emitter per effect type.
    public static class Fx
    {
        static ParticleSystem dust, spark, smoke, splash, money, fire; static Transform root;
        static ParticleSystem Make(string n, Material m, float life, float size, float grow, float grav, int max, Gradient g, bool stretch = false)
        {
            if (!root) { root = new GameObject("Fx").transform; Object.DontDestroyOnLoad(root.gameObject); }
            var o = new GameObject(n) { layer = Lay.Fx }; o.transform.SetParent(root); var p = o.AddComponent<ParticleSystem>(); p.Stop(); var a = p.main; a.loop = false; a.playOnAwake = false; a.startLifetime = life; a.startSize = size; a.maxParticles = max; a.simulationSpace = ParticleSystemSimulationSpace.World; a.gravityModifier = grav; a.startSpeed = 0; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var c = p.colorOverLifetime; c.enabled = true; c.color = g; if (grow != 1) { var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, grow)); } var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2; r.velocityScale = .05f; } return p;
        }
        static Gradient G(params (float t, Color c)[] k) { var g = new Gradient(); var a = new GradientColorKey[k.Length]; var b = new GradientAlphaKey[k.Length]; for (int i = 0; i < k.Length; i++) { a[i] = new(k[i].c, k[i].t); b[i] = new(k[i].c.a, k[i].t); } g.SetKeys(a, b); return g; }
        static void Emit(ParticleSystem p, Vector3 pos, Vector3 vel, float size, float life, Color c) { var e = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c }; p.Emit(e, 1); }
        static void Init()
        {
            if (dust) return; dust = Make("dust", Lib.fx, 1.4f, 1, 3, -.02f, 300, G((0, new Color(1, 1, 1, .5f)), (1, new Color(1, 1, 1, 0)))); smoke = Make("smoke", Lib.fx, 2.2f, .5f, 4.5f, -.06f, 400, G((0, new Color(1, 1, 1, .5f)), (1, new Color(1, 1, 1, 0)))); spark = Make("spark", Lib.fxAdd, .5f, .08f, .3f, 1, 300, G((0, new Color(1, .9f, .5f, 1)), (1, new Color(1, .3f, .05f, 0))), true); splash = Make("splash", Lib.fx, .8f, .3f, 1.6f, 1, 400, G((0, new Color(.85f, .93f, 1, .7f)), (1, new Color(.85f, .93f, 1, 0)))); fire = Make("fire", Lib.fxAdd, .6f, .5f, .3f, -.3f, 200, G((0, new Color(1, .7f, .2f, .9f)), (1, new Color(1, .1f, 0, 0))));
        }
        public static void Dust(Vector3 p, int n, float size = 1, Color? col = null) { Init(); var c = col ?? new Color(.62f, .54f, .44f); if (Sky.I && Sky.I.wet > .5f) { Splash(p, n); return; } for (int i = 0; i < n; i++) Emit(dust, p + Random.insideUnitSphere * .6f * size, Random.insideUnitSphere * 1.6f + Vector3.up * .7f, Random.Range(.5f, 1.2f) * size, Random.Range(.7f, 1.6f), c); }
        public static void Smoke(Vector3 p, Vector3 v, float size, Color c, float life = 1.8f) { Init(); Emit(smoke, p, v + Random.insideUnitSphere * .25f, size, life, c); }
        public static void Sparks(Vector3 p, int n, Vector3 dir = default) { Init(); for (int i = 0; i < n; i++) Emit(spark, p, dir * .4f + Random.insideUnitSphere * 5 + Vector3.up * 2, Random.Range(.04f, .10f), Random.Range(.25f, .7f), Color.white); }
        public static void Splash(Vector3 p, int n, float s = 1) { Init(); for (int i = 0; i < n; i++) Emit(splash, p + Random.insideUnitSphere * .5f * s, Random.insideUnitSphere * 2.4f * s + Vector3.up * 2.6f * s, Random.Range(.15f, .5f) * s, Random.Range(.4f, .9f), Color.white); }
        public static void Fire(Vector3 p) { Init(); Emit(fire, p + Random.insideUnitSphere * .3f, Vector3.up * 2, Random.Range(.3f, .8f), .6f, Color.white); }
        public static void Fountain(Vector3 p) { var g = new GameObject("fountain"); g.transform.position = p; g.AddComponent<FountainFx>(); Object.Destroy(g, 22); }
        class FountainFx : MonoBehaviour { void Update() { Init(); for (int i = 0; i < 3; i++) Emit(splash, transform.position + Vector3.up * .5f, Vector3.up * Random.Range(9, 13) + Random.insideUnitSphere * 1.1f, Random.Range(.25f, .6f), 1.9f, Color.white); } }
        public static ParticleSystem Precip(Transform parent, bool snow)
        {
            var o = new GameObject(snow ? "snow" : "rain") { layer = Lay.Fx }; o.transform.SetParent(parent); var p = o.AddComponent<ParticleSystem>(); p.Stop(); var a = p.main; a.startLifetime = snow ? 5 : .9f; a.startSpeed = 0; a.startSize = snow ? new ParticleSystem.MinMaxCurve(.05f, .12f) : .022f; a.maxParticles = 4000; a.simulationSpace = ParticleSystemSimulationSpace.World; a.startColor = snow ? new Color(1, 1, 1, .9f) : new Color(.75f, .82f, .92f, .34f); var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(44, 1, 44); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = snow ? new ParticleSystem.MinMaxCurve(-1.5f, 1) : new ParticleSystem.MinMaxCurve(-2, -1.4f); v.y = snow ? new ParticleSystem.MinMaxCurve(-3.4f, -2.2f) : new ParticleSystem.MinMaxCurve(-25, -21); v.z = new ParticleSystem.MinMaxCurve(snow ? -.6f : -.1f, snow ? .6f : .1f);
            var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Lib.fx; if (!snow) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1; } var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        public static void Follow(ParticleSystem p, Transform cam, float rate) { p.transform.position = cam.position + cam.forward.Flat().normalized * 12 + Vector3.up * 11; var e = p.emission; e.rateOverTime = rate; }
        public static LineRenderer Cable(float w, Color c, int pts = 14) { var g = new GameObject("cable") { layer = Lay.Fx }; var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = new Material(Lib.world); l.sharedMaterial.SetColor("_Paint", c); l.startWidth = l.endWidth = w; l.positionCount = pts; l.numCapVertices = 2; l.startColor = l.endColor = c; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; l.textureMode = LineTextureMode.Stretch; return l; }
        public static void Hang(LineRenderer l, Vector3 a, Vector3 b, float slack) { int n = l.positionCount; float sag = Mathf.Sqrt(Mathf.Max(0, slack)) * .55f; for (int i = 0; i < n; i++) { float t = i / (n - 1f); var p = Vector3.Lerp(a, b, t); p.y -= sag * 4 * t * (1 - t); if (sag > .05f && Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 6, 1 << Lay.World) && p.y < h.point.y + .03f) p.y = h.point.y + .03f; l.SetPosition(i, p); } }
    }

    /// Sound. Au.Play for UI, Au.At for world, Au.Loop for things that hum.
    public class Au : MonoBehaviour
    {
        public static Au I; public static float sfx = .9f, music = .55f, voice = .9f; readonly List<AudioSource> pool = new(); int next; AudioSource ui, mus, vox, rain, wind; float voxT; int station; public string forced;
        public static readonly (string clip, string name, string tag)[] Stations = { ("music_hook", "K-TOW 98.5 \"The Hook\"", "Bluegrass for people who back up for a living"), ("music_reddirt", "Red Dirt 104", "Songs about trucks, by trucks"), ("music_wreck", "The Wreck 66.6", "Loud guitars, louder ads for Brad"), ("music_smooth", "Smooth Traffic 88.1", "You are number 47 in the queue"), ("music_jingle", "The Jingle Hook", "All Christmas. All banjo. No mercy."), (null, "Radio Off", "Just you and your thoughts. Uh oh.") };
        void Awake() { I = this; for (int i = 0; i < 18; i++) { var a = new GameObject("a").AddComponent<AudioSource>(); a.transform.SetParent(transform); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4; a.maxDistance = 90; a.dopplerLevel = 0; a.playOnAwake = false; pool.Add(a); } ui = Src(); mus = Src(); mus.loop = true; vox = Src(); rain = Src(); rain.clip = Lib.Clip("rain"); rain.loop = true; rain.volume = 0; rain.Play(); wind = Src(); wind.clip = Lib.Clip("wind"); wind.loop = true; wind.volume = 0; wind.Play(); }
        AudioSource Src() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; return a; }
        public static void Play(string n, float v = 1, float pitch = 1) { if (!I) return; I.ui.pitch = pitch; I.ui.PlayOneShot(Lib.Clip(n), v * sfx); }
        public static void At(string n, Vector3 p, float v = 1, float pitch = 0) { if (!I) return; var a = I.pool[I.next++ % I.pool.Count]; a.transform.position = p; a.pitch = pitch == 0 ? Random.Range(.92f, 1.08f) : pitch; a.PlayOneShot(Lib.Clip(n), v * sfx); }
        public static void Later(string n, float t, float v) { if (I) I.StartCoroutine(I.L(n, t, v)); } System.Collections.IEnumerator L(string n, float t, float v) { yield return new WaitForSecondsRealtime(t); Play(n, v); }
        public static AudioSource Loop(Transform t, string n, float max = 70) { var a = t.gameObject.AddComponent<AudioSource>(); a.clip = Lib.Clip(n); a.loop = true; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 5; a.maxDistance = max; a.dopplerLevel = .2f; a.volume = 0; a.time = Random.value * a.clip.length * .9f; a.Play(); return a; }
        public int Station { get => station; set { station = (value + Stations.Length) % Stations.Length; Save.D.station = station; } }
        public static void Babble(float pitch, float v = .5f) { if (!I || I.voxT > 0) return; I.vox.pitch = pitch * Random.Range(.90f, 1.12f); I.vox.PlayOneShot(Lib.Clip("v" + Random.Range(0, 24)), v * voice); I.voxT = .085f / Mathf.Clamp(pitch, .7f, 1.4f); }
        /// Somebody says a recorded line. How far their mouth is open comes from the sound itself, where the platform lets us listen.
        public static void Speak(AudioClip c) { if (!I) return; I.vox.Stop(); I.vox.clip = c; I.vox.pitch = 1; I.vox.volume = voice; I.vox.Play(); } public static void Hold(bool on) { if (!I || !I.vox.clip) return; if (on) I.vox.Pause(); else I.vox.UnPause(); } public static void Shut() { if (I && I.vox.clip) { I.vox.Stop(); I.vox.clip = null; } I.gab = -1; }
        float gab = -1; readonly float[] ear = new float[256]; public static float Gab => I ? I.gab : -1;
        void Listen() { if (Application.platform == RuntimePlatform.WebGLPlayer || !vox.clip || !vox.isPlaying || voice < .02f) { gab = -1; return; } vox.GetOutputData(ear, 0); float s = 0; foreach (var x in ear) s += x * x; float l = Mathf.Clamp01(Mathf.Sqrt(s / ear.Length) / voice * 5.5f); gab = Mathf.Lerp(Mathf.Max(0, gab), l, l > gab ? .7f : .35f); }
        public bool radioOn = true, muffled; float dl;
        void Update()
        {
            Listen(); if (vox.clip) vox.volume = voice; voxT -= Time.unscaledDeltaTime; string want = forced ?? (radioOn ? Stations[station].clip : null); var c = want == null ? null : Lib.Clip(want); float tv = c ? music * (forced != null ? .8f : muffled ? .16f : .5f) : 0; if (Talk.I && Talk.I.Speaking) tv *= .32f; if (mus.clip != c) { mus.volume = Mathf.MoveTowards(mus.volume, 0, Time.unscaledDeltaTime * 1.6f); if (mus.volume < .01f) { mus.clip = c; if (c) { mus.time = forced == null ? Random.value * c.length * .8f : 0; mus.Play(); } } } else mus.volume = Mathf.MoveTowards(mus.volume, tv, Time.unscaledDeltaTime * .8f);
            if (Sky.I) { rain.volume = Sky.I.rain * .5f * sfx; wind.volume = Mathf.Max(Sky.I.wx == Wx.Tornado ? .9f : 0, Sky.I.cloud * .10f) * sfx; }
        }
    }
}
