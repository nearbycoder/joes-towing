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
        static void Emit(ParticleSystem p, Vector3 pos, Vector3 vel, float size, float life, Color c) { if (p != spark && p != fire && Sky.I) { float k = Mathf.Lerp(1, .45f, Sky.I.night); c.r *= k; c.g *= k; c.b *= k; } var e = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c }; p.Emit(e, 1); }
        static void Init()
        {
            if (dust) return; dust = Make("dust", Lib.fx, 1.4f, 1, 3, -.02f, 300, G((0, new Color(1, 1, 1, .5f)), (1, new Color(1, 1, 1, 0)))); smoke = Make("smoke", Lib.fx, 2.2f, .5f, 4.5f, -.06f, 400, G((0, new Color(1, 1, 1, .5f)), (1, new Color(1, 1, 1, 0)))); spark = Make("spark", Lib.fxAdd, .5f, .08f, .3f, 1, 300, G((0, new Color(1, .9f, .5f, 1)), (1, new Color(1, .3f, .05f, 0))), true); splash = Make("splash", Lib.fx, .8f, .3f, 1.6f, 1, 400, G((0, new Color(.85f, .93f, 1, .7f)), (1, new Color(.85f, .93f, 1, 0)))); fire = Make("fire", Lib.fxAdd, .6f, .5f, .3f, -.3f, 200, G((0, new Color(1, .7f, .2f, .9f)), (1, new Color(1, .1f, 0, 0))));
        }
        public static void Dust(Vector3 p, int n, float size = 1, Color? col = null) { Init(); var c = col ?? Color.Lerp(new Color(.62f, .54f, .44f), new Color(.92f, .94f, .97f), Sky.I ? Sky.I.snow : 0); if (Sky.I && Sky.I.wet > .5f) { Splash(p, n); return; } for (int i = 0; i < n; i++) Emit(dust, p + Random.insideUnitSphere * .6f * size, Random.insideUnitSphere * 1.6f + Vector3.up * .7f, Random.Range(.5f, 1.2f) * size, Random.Range(.7f, 1.6f), c); }
        public static void Smoke(Vector3 p, Vector3 v, float size, Color c, float life = 1.8f) { Init(); Emit(smoke, p, v + Random.insideUnitSphere * .25f, size, life, c); }
        public static void Sparks(Vector3 p, int n, Vector3 dir = default) { Init(); for (int i = 0; i < n; i++) Emit(spark, p, dir * .4f + Random.insideUnitSphere * 5 + Vector3.up * 2, Random.Range(.04f, .10f), Random.Range(.25f, .7f), Color.white); }
        public static void Splash(Vector3 p, int n, float s = 1) { Init(); for (int i = 0; i < n; i++) Emit(splash, p + Random.insideUnitSphere * .5f * s, Random.insideUnitSphere * 2.4f * s + Vector3.up * 2.6f * s, Random.Range(.15f, .5f) * s, Random.Range(.4f, .9f), Color.white); }
        public static void Fire(Vector3 p) { Init(); Emit(fire, p + Random.insideUnitSphere * .3f, Vector3.up * 2, Random.Range(.3f, .8f), .6f, Color.white); }
        public static void Fountain(Vector3 p) { var g = new GameObject("fountain"); g.transform.position = p; g.AddComponent<FountainFx>(); Object.Destroy(g, 22); }
        class FountainFx : MonoBehaviour { void Update() { Init(); for (int i = 0; i < 3; i++) Emit(splash, transform.position + Vector3.up * .5f, Vector3.up * Random.Range(9, 13) + Random.insideUnitSphere * 1.1f, Random.Range(.25f, .6f), 1.9f, Color.white); } }
        public static ParticleSystem Precip(Transform parent, bool snow)
        {
            var o = new GameObject(snow ? "snow" : "rain") { layer = Lay.Fx }; o.transform.SetParent(parent); var p = o.AddComponent<ParticleSystem>(); p.Stop(); var a = p.main; a.startLifetime = snow ? 5 : .9f; a.startSpeed = 0; a.startSize = snow ? new ParticleSystem.MinMaxCurve(.05f, .12f) : new ParticleSystem.MinMaxCurve(.028f, .05f); a.maxParticles = 4000; a.simulationSpace = ParticleSystemSimulationSpace.World; a.startColor = snow ? new Color(1, 1, 1, .9f) : new Color(.84f, .90f, .98f, .55f); var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = snow ? new Vector3(44, 1, 44) : new Vector3(32, 1, 32); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = snow ? new ParticleSystem.MinMaxCurve(-1.5f, 1) : new ParticleSystem.MinMaxCurve(-2, -1.4f); v.y = snow ? new ParticleSystem.MinMaxCurve(-3.4f, -2.2f) : new ParticleSystem.MinMaxCurve(-25, -21); v.z = new ParticleSystem.MinMaxCurve(snow ? -.6f : -.1f, snow ? .6f : .1f);
            var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Lib.fx; if (!snow) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .05f; r.lengthScale = 1; } var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        /// It falls where the truck is going to be by the time it gets down here.
        public static void Follow(ParticleSystem p, Transform cam, float rate, float lead) { var v = Player.I && Player.I.inCar ? Player.I.inCar.rb.linearVelocity.Flat() : Vector3.zero; p.transform.position = cam.position + cam.forward.Flat().normalized * 12 + Vector3.up * 11 + v * lead; var e = p.emission; e.rateOverTime = rate; }
        public static LineRenderer Cable(float w, Color c, int pts = 14) { var g = new GameObject("cable") { layer = Lay.Fx }; var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = new Material(Lib.world); l.sharedMaterial.SetColor("_Paint", c); l.startWidth = l.endWidth = w; l.positionCount = pts; l.numCapVertices = 2; l.startColor = l.endColor = c; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; l.textureMode = LineTextureMode.Stretch; return l; }
        public static void Hang(LineRenderer l, Vector3 a, Vector3 b, float slack) { int n = l.positionCount; float sag = Mathf.Sqrt(Mathf.Max(0, slack)) * .55f; for (int i = 0; i < n; i++) { float t = i / (n - 1f); var p = Vector3.Lerp(a, b, t); p.y -= sag * 4 * t * (1 - t); if (sag > .05f && Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 6, 1 << Lay.World) && p.y < h.point.y + .03f) p.y = h.point.y + .03f; l.SetPosition(i, p); } }
    }

    /// Sound. Au.Play for UI, Au.At for world, Au.Loop for things that hum.
    public class Au : MonoBehaviour
    {
        public static Au I; public static float sfx = .9f, music = .55f, voice = .9f; readonly List<AudioSource> pool = new(); int next; AudioSource ui, mus, vox, rain, wind; float voxT; static int station => Mathf.Clamp(Save.D.station, 0, Stations.Length - 1); public string forced;
        /// How loud the machinery may be: nothing while the game is stopped, half while somebody is talking.
        public static float bed = 1;
        public static readonly (string[] songs, string name, string tag)[] Stations = { (new[] { "hook_theme", "hook_backin", "hook_breakdown" }, "K-TOW 98.5 \"The Hook\"", "Bluegrass for people who back up for a living"), (new[] { "red_neutral", "red_porch", "red_shiny" }, "Red Dirt 104", "Songs about trucks, by trucks"), (new[] { "wreck_dent", "wreck_floor" }, "The Wreck 66.6", "Loud guitars, louder ads for Brad"), (new[] { "smooth_hold", "smooth_call" }, "Smooth Traffic 88.1", "You are number 47 in the queue"), (new[] { "jingle_ditch", "jingle_porch" }, "The Jingle Hook", "All Christmas. All banjo. No mercy."), (null, "Radio Off", "Just you and your thoughts. Uh oh.") };
        static readonly Dictionary<string, string> Titles = new() { ["hook_theme"] = "Joe's Towing", ["hook_backin"] = "Beep Beep Beep (I'm Backin' Up)", ["hook_breakdown"] = "Breakdown on the Breakdown Lane", ["red_neutral"] = "She Left Me in Neutral", ["red_porch"] = "Tater's Day Off", ["red_shiny"] = "Shiny Side Up", ["wreck_dent"] = "Dent in My Heart", ["wreck_floor"] = "Totaled", ["smooth_hold"] = "Hold Music No. 9", ["smooth_call"] = "Your Call Is Important to Us", ["jingle_ditch"] = "Santa's in the Ditch", ["jingle_porch"] = "Snow Chains" };
        void Awake() { I = this; for (int i = 0; i < 18; i++) { var a = new GameObject("a").AddComponent<AudioSource>(); a.transform.SetParent(transform); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4; a.maxDistance = 90; a.dopplerLevel = 0; a.playOnAwake = false; pool.Add(a); } ui = Src(); mus = Src(); mus.loop = true; vox = Src(); rain = Src(); rain.clip = Lib.Clip("rain"); rain.loop = true; rain.volume = 0; rain.Play(); wind = Src(); wind.clip = Lib.Clip("wind"); wind.loop = true; wind.volume = 0; wind.Play(); day = Amb("amb_day"); eve = Amb("amb_night"); road = Amb("road"); flow = Amb("river"); }
        AudioSource day, eve, road, flow; AudioSource Amb(string n) { var a = Src(); a.clip = Lib.Clip(n); a.loop = true; a.volume = 0; if (a.clip) { a.time = Random.value * a.clip.length * .9f; a.Play(); } return a; }
        AudioSource Src() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; return a; }
        public static void Play(string n, float v = 1, float pitch = 1) { if (!I) return; var c = Lib.Clip(n); if (!c) return; I.ui.pitch = pitch; I.ui.PlayOneShot(c, v * sfx); }
        public static void At(string n, Vector3 p, float v = 1, float pitch = 0) { if (!I) return; var c = Lib.Clip(n); if (!c) return; var a = I.pool[I.next++ % I.pool.Count]; a.transform.position = p; a.pitch = pitch == 0 ? Random.Range(.92f, 1.08f) : pitch; a.PlayOneShot(c, v * sfx); }
        public static void Later(string n, float t, float v) { if (I) I.StartCoroutine(I.L(n, t, v)); } System.Collections.IEnumerator L(string n, float t, float v) { yield return new WaitForSecondsRealtime(t); Play(n, v); }
        public static AudioSource Loop(Transform t, string n, float max = 70) { var a = t.gameObject.AddComponent<AudioSource>(); a.clip = Lib.Clip(n); a.loop = true; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 5; a.maxDistance = max; a.dopplerLevel = .2f; a.volume = 0; a.time = Random.value * a.clip.length * .9f; a.Play(); return a; }
        public int Station { get => station; set => Save.D.station = (value + Stations.Length) % Stations.Length; }
        public static void Babble(float pitch, float v = .5f) { if (!I || I.voxT > 0) return; I.vox.pitch = pitch * Random.Range(.90f, 1.12f); I.vox.PlayOneShot(Lib.Clip("v" + Random.Range(0, 24)), v * voice); I.voxT = .085f / Mathf.Clamp(pitch, .7f, 1.4f); }
        /// Somebody says a recorded line. How far their mouth is open comes from the sound itself, where the platform lets us listen.
        public static void Speak(AudioClip c) { if (!I) return; I.fade = 0; I.vox.Stop(); I.vox.clip = c; I.vox.pitch = 1; I.vox.volume = voice; I.vox.time = 0; I.vox.Play(); }
        /// Still making noise, and how far into the recording we are.
        public static bool Talking => I && I.vox.clip && I.vox.isPlaying; public static float Heard => I && I.vox.clip && I.vox.isPlaying ? I.vox.time : 0;
        public static void Hold(bool on) { if (!I || !I.vox.clip) return; if (on) I.vox.Pause(); else I.vox.UnPause(); }
        /// Quiet, please. Cut in the middle of a word it fades instead of clicking.
        public static void Shut(bool soft = false) { if (!I) return; if (soft && Talking) I.fade = 1; else if (I.vox.clip) { I.vox.Stop(); I.vox.clip = null; } I.gab = -1; } float fade;
        float gab = -1; readonly float[] ear = new float[256]; public static float Gab => I ? I.gab : -1;
        void Listen() { if (Application.platform == RuntimePlatform.WebGLPlayer || !vox.clip || !vox.isPlaying || voice < .02f) { gab = -1; return; } vox.GetOutputData(ear, 0); float s = 0; foreach (var x in ear) s += x * x; float l = Mathf.Clamp01(Mathf.Sqrt(s / ear.Length) / voice * 5.5f); gab = Mathf.Lerp(Mathf.Max(0, gab), l, l > gab ? .7f : .35f); }
        // ---- the radio: a station has a few songs and plays them in turn, starting somewhere in the middle of one, like radios do
        string song; int tuned = -1, track; bool seek, cut;
        string Want() { if (forced != null) { cut |= forced == "tension"; return forced; } if (!radioOn || Stations[station].songs is not { } l) { tuned = -1; return null; } if (tuned != station) { tuned = station; track = Random.Range(0, l.Length); seek = true; } if (cut) { cut = false; track++; seek = true; } return l[track % l.Length]; }
        void Radio()
        {
            string want = Want(); float tv = want == null ? 0 : music * (forced != null ? .8f : muffled ? .22f : .8f); if (Talk.I && Talk.I.Speaking) tv *= .20f;
            if (song != want) { mus.volume = Mathf.MoveTowards(mus.volume, 0, Time.unscaledDeltaTime * 1.6f); if (mus.volume > .01f && mus.isPlaying) return; mus.Stop(); mus.clip = null; Tunes.Drop(song); song = want; if (song != null) Tunes.Ask(song); return; }
            if (song == null) return; if (!mus.clip) { var c = Tunes.Get(song); if (!c) return; mus.clip = c; mus.loop = forced != null; mus.volume = 0; mus.time = seek && forced == null ? Random.value * c.length * .6f : 0; seek = false; mus.Play(); if (forced == null && !muffled && Game.I && Game.I.playing && Titles.TryGetValue(song, out var t)) Hud.Toast("<size=20>\u266a</size> " + t, Ui.Cream); return; }
            mus.volume = Mathf.MoveTowards(mus.volume, tv, Time.unscaledDeltaTime * .8f); if (forced == null && !mus.isPlaying && Application.isFocused && !AudioListener.pause) { track++; if (Stations[station].songs.Length == 1) mus.Play(); }
        }
        public bool radioOn = true, muffled; float dl;
        void Update()
        {
            bed = Mathf.MoveTowards(bed, Time.timeScale == 0 ? 0 : Talk.I && Talk.I.Speaking ? .5f : 1, Time.unscaledDeltaTime * 4); Listen(); if (fade > 0 && (fade -= Time.unscaledDeltaTime * 5.5f) <= 0) { fade = 0; vox.Stop(); vox.clip = null; } if (vox.clip) vox.volume = voice * (fade > 0 ? fade : 1); voxT -= Time.unscaledDeltaTime; Radio();
            if (Sky.I && World.I && World.I.ready) { float o = (Player.I && Player.I.inCar ? .22f : 1) * (1 - .8f * Sky.I.rain) * (1 - .7f * Sky.I.snow) * sfx * (Talk.I && Talk.I.Speaking ? .5f : 1); day.volume = Mathf.MoveTowards(day.volume, o * .30f * (1 - Sky.I.night), Time.unscaledDeltaTime * .3f); eve.volume = Mathf.MoveTowards(eve.volume, o * .26f * Sky.I.night, Time.unscaledDeltaTime * .3f); }
            if (Player.I && World.I && World.I.ready)
            {
                var car = Player.I.inCar; var pp = Player.I.Pos; float rs = car ? Mathf.InverseLerp(4, 30, Mathf.Abs(car.speed)) : 0, ud = Time.unscaledDeltaTime; road.volume = Mathf.MoveTowards(road.volume, rs * .5f * sfx * bed, ud * 1.5f); if (rs > 0) road.pitch = .75f + rs * .5f;
                flow.volume = Mathf.MoveTowards(flow.volume, Mathf.InverseLerp(170, 75, Map.RiverDist(pp.x, pp.z, out _)) * (car ? .10f : .32f) * sfx * bed, ud * .5f);
            }
            if (Sky.I) { rain.volume = Sky.I.rain * .5f * sfx; wind.volume = Mathf.Max(Sky.I.wx == Wx.Tornado ? .9f : 0, Sky.I.cloud * .10f) * sfx; }
        }
    }

    /// Songs are big, so only the one that is playing is kept. The browser version streams them from beside the game.
    public static class Tunes
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        static readonly Dictionary<string, AudioClip> got = new(); static readonly HashSet<string> asked = new(); static float again;
        public static void Ask(string n)
        {
            if (Time.unscaledTime < again || !asked.Add(n)) return; var rq = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(Application.streamingAssetsPath + "/song/" + n + ".mp3", AudioType.MPEG); ((UnityEngine.Networking.DownloadHandlerAudioClip)rq.downloadHandler).compressed = true;
            rq.SendWebRequest().completed += _ => { if (rq.result != UnityEngine.Networking.UnityWebRequest.Result.Success) { asked.Remove(n); again = Time.unscaledTime + 10; } else if (asked.Contains(n)) got[n] = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(rq); rq.Dispose(); };
        }
        public static AudioClip Get(string n) { Ask(n); return got.TryGetValue(n, out var c) && c.loadState == AudioDataLoadState.Loaded ? c : null; }
        public static void Drop(string n) { if (n == null) return; asked.Remove(n); if (got.Remove(n, out var c)) Object.Destroy(c); }
#else
        static ResourceRequest rq; static string name;
        public static void Ask(string n) { if (name == n) return; name = n; rq = Resources.LoadAsync<AudioClip>("Song/" + n); }
        public static AudioClip Get(string n) { Ask(n); return rq.isDone ? rq.asset as AudioClip : null; }
        public static void Drop(string n) { if (n == null || name != n) return; if (rq.isDone && rq.asset) Resources.UnloadAsset(rq.asset); name = null; rq = null; }
#endif
    }
}
