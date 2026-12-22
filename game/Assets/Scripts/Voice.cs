using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace JoesTowing
{
    /// Finds the recording of a line. They are made by audio/voice.py and named after a hash of who says what.
    public static class Voice
    {
        static readonly Regex aside = new(@"\*[^*]*\*|\([^)]*\)"), space = new(@"\s+"); static readonly HashSet<string> moaned = new();
        /// What is actually said out loud: no *stage directions* and nothing (in brackets).
        public static string Spoken(string t) => space.Replace(aside.Replace(t, " "), " ").Trim();
        static string Key(string who, string text) { ulong h = 0xcbf29ce484222325; foreach (var b in Encoding.UTF8.GetBytes(who + "|" + text)) h = unchecked((h ^ b) * 0x100000001b3); return "Voice/" + h.ToString("x16"); }
        static bool Words(string s) { foreach (var c in s) if (char.IsLetterOrDigit(c)) return true; return false; }
        static bool Mute(string who) => who is "you" or "cow" or "goose" or "dog";
#if UNITY_WEBGL && !UNITY_EDITOR
        // The browser version fetches each line when somebody is about to say it, so the first download stays small.
        class Tape { public AudioClip clip; public bool done; public float at; } static readonly Dictionary<string, Tape> tapes = new(); static HashSet<string> known;
        static bool Known(string k) { if (known == null) { known = new(); var t = Resources.Load<TextAsset>("voices"); if (t) foreach (var l in t.text.Split('\n')) if (l.Length > 0) known.Add(l.Trim()); } return known.Contains(k); }
        static Tape Fetch(string who, string part)
        {
            if (Mute(who)) return null; var s = Spoken(part); if (!Words(s)) return null; var k = Key(who, s)[6..]; if (!Known(k)) return null; if (tapes.TryGetValue(k, out var t)) { t.at = Time.unscaledTime; return t; } t = tapes[k] = new Tape { at = Time.unscaledTime };
            var rq = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(Application.streamingAssetsPath + "/voice/" + k + ".mp3", AudioType.MPEG); rq.SendWebRequest().completed += _ => { if (rq.result == UnityEngine.Networking.UnityWebRequest.Result.Success) t.clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(rq); t.done = true; rq.Dispose(); }; return t;
        }
        public static void Warm(string who, string part) => Fetch(who, part);
        public static bool Ready(string who, string[] parts) { bool ok = true; foreach (var p in parts) { var t = Fetch(who, p); ok &= t == null || t.done && (!t.clip || t.clip.loadState != AudioDataLoadState.Loading); } return ok; }
        public static AudioClip Get(string who, string part) => Fetch(who, part)?.clip;
        /// Also throws out lines that were fetched and then never said, and ones that never arrived, so they can be asked for again.
        static readonly List<string> stale = new(); public static void Done(AudioClip c) { stale.Clear(); foreach (var (k, t) in tapes) if (t.clip == c || t.done && Time.unscaledTime - t.at > 90) stale.Add(k); foreach (var k in stale) if (tapes.Remove(k, out var t) && t.clip) Object.Destroy(t.clip); }
#else
        public static bool Ready(string who, string[] parts) => true;
        public static void Warm(string who, string part) { if (Mute(who) || Talk.fast) return; var s = Spoken(part); if (Words(s)) Resources.LoadAsync<AudioClip>(Key(who, s)); }
        public static AudioClip Get(string who, string part)
        {
            if (Mute(who)) return null; var s = Spoken(part); if (!Words(s)) return null; var c = Resources.Load<AudioClip>(Key(who, s)); if (!c && Talk.fast && moaned.Add(who + s)) Debug.Log($"NOVOICE {who}|{s}"); return c;
        }
        public static void Done(AudioClip c) { if (!Talk.fast) Resources.UnloadAsset(c); }
#endif
    }
}
