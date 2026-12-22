using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JoesTowing
{
    /// The posters that hang around while Tulsa gets built. Each one is two layers, somebody and somewhere, sliding past each other.
    /// In a browser the web page shows the same pictures itself (it can keep them moving while this thread is busy pouring concrete), so there this only reports.
    public class Loader : MonoBehaviour
    {
        static readonly (string id, string name, string line)[] All = {
            ("joe", "JOE", "He answers the phone."), ("darlene", "DARLENE", "Dispatch. Judgment. Snacks."), ("dub", "UNCLE DUB", "The geese know what they did."), ("tater", "TATER", "Permanent trainee."), ("rhonda", "RHONDA", "She lifts. So does her truck."),
            ("chad", "CHAD", "Premium. Elite. Damp."), ("gary", "GARY", "He can explain. He would rather not."), ("goose", "THE GEESE", "First the park. Now downtown."), ("xmas", "MERRY CHRISTMAS", "Some towing required.") };
        static readonly string[] Tips = { "Back up slowly. The truck eases up to the bumper by itself.", "Car on its roof? Hook the high side and pull it sideways.", "Safety chains pay a tip. They also keep the car.", "A smooth ride is a good tip. A smooth ride is a good tip. So is a really, really un-smooth one.", "Bigger trucks open up jobs that pay several times more.", "Stuck? Uncle Dub is in the pause menu. Fifty bucks, no questions.", "Crew members earn money in the trucks you aren't driving.", "Golden hubcaps are hidden all over Tulsa. They're worth more every time.", "Geese do not yield.", "The cable pulls toward the truck. Where you park is where it goes." };
        class Slide { public GameObject g; public CanvasGroup cg; public RectTransform bg, fg, words; public Texture2D a, b; public float t; public int dir; public bool up; public CanvasGroup wg; }
        readonly List<Slide> on = new(); readonly List<int> order = new(); RectTransform stage, talk, cover; Text joke; float want, shown, age; bool web, closing; CanvasGroup cg; int turn; public const float Each = 6.5f;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void JoeLoad(float p, string s); [System.Runtime.InteropServices.DllImport("__Internal")] static extern void JoeReady();
#else
        static void JoeLoad(float p, string s) { } static void JoeReady() { }     // only a web page has these
#endif

        public static Loader Make(Transform ui, string first = null)
        {
            var r = Ui.Img(ui, U.Hex("#0b0f17"), null, true).rectTransform.Fill(); var l = r.gameObject.AddComponent<Loader>(); l.cg = r.gameObject.AddComponent<CanvasGroup>(); l.web = Application.platform == RuntimePlatform.WebGLPlayer; if (l.web) return l;
            l.stage = Ui.Box(r, "posters").Fill(); l.stage.gameObject.AddComponent<RectMask2D>();
            // a dark floor for the words to stand on
            var gt = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) gt.SetPixel(0, y, new Color(.02f, .025f, .05f, Mathf.Pow(1 - y / 63f, 1.5f) * .85f)); gt.Apply(); var sh = Ui.Box(r, "floor").gameObject.AddComponent<RawImage>(); sh.texture = gt; sh.raycastTarget = false; sh.rectTransform.anchorMin = Vector2.zero; sh.rectTransform.anchorMax = new Vector2(1, .42f); sh.rectTransform.offsetMin = sh.rectTransform.offsetMax = Vector2.zero;
            float pad = Application.isMobilePlatform ? 56 : 44; var logo = Ui.Txt(r, "JOE'S <color=#fff6e0>TOWING</color>", 50, Ui.Red, Lib.fat, TextAnchor.UpperRight, true); logo.rectTransform.At(1, 1, -pad, -30, 700, 64); if (Game.Christmas) Ui.Txt(r, "TO: JOE      FROM: YOUR FAVORITE SIBLING", 21, Ui.Yellow, Lib.bold, TextAnchor.UpperRight, true).rectTransform.At(1, 1, -pad, -90, 700, 30);
            l.joke = Ui.Txt(r, "", 24, Ui.Cream, Lib.slim, TextAnchor.LowerLeft, true); l.joke.rectTransform.At(0, 0, pad, 36, 900, 40); var back = Ui.Img(r, U.Hex("#10151f")).rectTransform; back.anchorMin = Vector2.zero; back.anchorMax = new Vector2(1, 0); back.pivot = Vector2.zero; back.sizeDelta = new Vector2(0, 14); back.anchoredPosition = Vector2.zero; var st = Ui.Img(back, Color.white, Ui.Stripes); st.rectTransform.Fill(); st.pixelsPerUnitMultiplier = 4; l.cover = Ui.Img(back, U.Hex("#10151f")).rectTransform; l.cover.anchorMin = Vector2.zero; l.cover.anchorMax = Vector2.one; l.cover.offsetMin = l.cover.offsetMax = Vector2.zero;
            l.talk = Ui.Box(r, "who").Fill();
            // the season first, then Joe for somebody new, then whoever
            var left = new List<int>(); for (int i = 0; i < All.Length; i++) if (All[i].id != "xmas") left.Add(i); while (left.Count > 0) { int k = left[UnityEngine.Random.Range(0, left.Count)]; left.Remove(k); l.order.Add(k); } void Lead(string id) { int k = Array.FindIndex(All, p => p.id == id); l.order.Remove(k); l.order.Insert(0, k); }
            if (!Save.Exists) Lead("joe"); if (Game.Christmas) Lead("xmas"); if (first != null) Lead(first); l.StartCoroutine(l.Show()); return l;
        }
        /// How far along the city is, 0 to 1, and something to say about it.
        public void Set(float p, string s) { want = Mathf.Max(want, p); if (web) JoeLoad(p, s ?? ""); else if (s != null && joke) joke.text = s; }

        IEnumerator Show()
        {
            while (!closing)
            {
                var (id, name, line) = All[order[turn % order.Count]]; var ra = Resources.LoadAsync<Texture2D>("Load/" + id + "_bg"); yield return ra; var rb = Resources.LoadAsync<Texture2D>("Load/" + id + "_fg"); yield return rb; if (closing) yield break;
                var s = new Slide { a = (Texture2D)ra.asset, b = (Texture2D)rb.asset, dir = turn % 2 == 0 ? 1 : -1 }; var r = Ui.Box(stage, id).Fill(); s.g = r.gameObject; s.cg = s.g.AddComponent<CanvasGroup>(); s.cg.alpha = 0; RawImage Pic(Texture2D t) { var i = Ui.Box(r, "pic").gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; return i; }
                s.bg = Pic(s.a).rectTransform; s.fg = Pic(s.b).rectTransform; s.words = Ui.Box(talk, "words").At(1, 0, 0, 0, 1000, 190); s.up = id is "xmas" or "tater" or "rhonda"; s.wg = s.words.gameObject.AddComponent<CanvasGroup>(); float pad = Application.isMobilePlatform ? 56 : 44; Text W(string x, int z, Color c, Font f, float y, float ol) { var t = Ui.Txt(s.words, x, z, c, f, TextAnchor.LowerRight); t.rectTransform.At(1, 0, -pad, y, 1000, z * 1.2f); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.04f, .03f, .08f, .95f); o.effectDistance = new Vector2(ol, -ol); return t; }
                W(name, 104, Ui.Yellow, Lib.fat, 78, 4); W(line, 33, Ui.Cream, Lib.bold, 40, 2); on.Add(s); if (turn > 0) joke.text = Tips[(turn * 7 + order[0]) % Tips.Length]; turn++; Place(s); for (float t = 0; t < Each; t += Time.unscaledDeltaTime) yield return null;
            }
        }
        /// Slow camera, quick entrance. The person moves more than the place does, which is the whole trick.
        void Place(Slide s)
        {
            var z = stage.rect.size; float k = s.t / (Each + 1), inn = 1 - Mathf.Pow(1 - Mathf.Clamp01(s.t / 1.1f), 4); s.cg.alpha = Mathf.SmoothStep(0, 1, s.t / .7f); float w = Mathf.Max(z.x, z.y * 16 / 9f), d = (k - .5f) * s.dir;
            s.bg.anchorMin = s.bg.anchorMax = s.bg.pivot = new Vector2(.5f, .5f); s.bg.sizeDelta = new Vector2(w, w * 9 / 16); s.bg.localScale = Vector3.one * Mathf.Lerp(1.14f, 1.07f, k); s.bg.anchoredPosition = new Vector2(-d * w * .035f, Mathf.Max(0, w * 9 / 16 - z.y) * .36f);     // on a wide phone it is the sky that gets trimmed, not the trucks
            float h = z.y * 1.08f; s.fg.anchorMin = s.fg.anchorMax = new Vector2(.27f, 1); s.fg.pivot = new Vector2(.5f, 1); s.fg.sizeDelta = new Vector2(h * 13 / 15, h); s.fg.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.07f, k); s.fg.anchoredPosition = new Vector2(d * w * .045f - (1 - inn) * w * .22f, h * .015f); s.words.anchoredPosition = new Vector2((1 - inn) * w * .25f, s.up ? z.y - 330 : 24); s.wg.alpha = s.cg.alpha * (on.Count > 1 && on[0] == s ? 1 - Mathf.Clamp01(on[^1].t / .3f) : 1);
        }
        void Update()
        {
            if (web) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); age += dt; shown = Mathf.MoveTowards(U.Damp(shown, want, 5, dt), want, dt * .05f); cover.anchorMin = new Vector2(Mathf.Clamp01(shown), 0); foreach (var s in on) { s.t += dt; Place(s); }
            while (on.Count > 1 && on[1].t > .8f) { Drop(on[0]); on.RemoveAt(0); }
        }
        void Drop(Slide s) { if (s.g) Destroy(s.g); if (s.words) Destroy(s.words.gameObject); if (s.a) Resources.UnloadAsset(s.a); if (s.b) Resources.UnloadAsset(s.b); }
        /// The city is standing. Give the picture a moment, then get out of the way.
        public IEnumerator Done()
        {
            Set(1, null); if (web) { JoeReady(); Destroy(gameObject); yield break; } while (on.Count == 0 && age < 6 || age < 4.2f && !Input_()) yield return null; closing = true; for (float a = 1; a > 0; a -= Mathf.Min(Time.unscaledDeltaTime, .05f) * 1.7f) { cg.alpha = a * a * (3 - 2 * a); yield return null; } foreach (var s in on) Drop(s); on.Clear(); Destroy(gameObject);
        }
        static bool Input_() { var k = UnityEngine.InputSystem.Keyboard.current; var m = UnityEngine.InputSystem.Mouse.current; var g = UnityEngine.InputSystem.Gamepad.current; return k != null && k.anyKey.isPressed || m != null && m.leftButton.isPressed || g != null && g.buttonSouth.isPressed; }
    }
}
