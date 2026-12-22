using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JoesTowing
{
    /// A tiny UI kit on top of uGUI. Everything is built in code from one rounded sprite and three fonts.
    public static class Ui
    {
        public static readonly Color Ink = U.Hex("#141a24"), Panel = new(.075f, .095f, .135f, .93f), Panel2 = new(.125f, .155f, .21f, 1), Yellow = U.Hex("#ffc933"), Red = U.Hex("#e8412f"), Green = U.Hex("#53c96b"), Cream = U.Hex("#fff6e0"), Dim = U.Hex("#9fb0c6"), Blue = U.Hex("#4aa8ff"), Clear = new(0, 0, 0, 0);
        static Sprite round, pill, circle, ring, stripes, soft;
        public static Sprite Round => round ??= Make(64, 18, false); public static Sprite Pill => pill ??= Make(64, 31, false); public static Sprite Circle => circle ??= Make(128, 63, false, false); public static Sprite Ring => ring ??= Make(128, 63, true, false); public static Sprite Soft => soft ??= MakeSoft(); public static Sprite Stripes => stripes ??= MakeStripes();
        static Sprite Make(int n, float r, bool hollow, bool slice = true)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float cx = Mathf.Max(r - x - .5f, x + .5f - (n - r), 0), cy = Mathf.Max(r - y - .5f, y + .5f - (n - r), 0); float d = r - Mathf.Sqrt(cx * cx + cy * cy); float a = Mathf.Clamp01(d + .5f); if (hollow) a *= Mathf.Clamp01(10 - d); t.SetPixel(x, y, new Color(1, 1, 1, a)); }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, slice ? Vector4.one * (r + 1 > n / 2 ? n / 2 - 1 : r) : Vector4.zero);
        }
        static Sprite MakeSoft() { int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d))); } t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2); }
        static Sprite MakeStripes() { int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Repeat(x + y, 64); float a = Mathf.Clamp01(Mathf.Min(d, 32 - d) + .5f); t.SetPixel(x, y, Color.Lerp(U.Hex("#17181b"), U.Hex("#ffc933"), a)); } t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect); }

        public static Canvas Root;
        public static Canvas MakeCanvas()
        {
            var g = new GameObject("UI"); Root = g.AddComponent<Canvas>(); if (Game.Batch) { Root.renderMode = RenderMode.ScreenSpaceCamera; Root.planeDistance = .2f; } else Root.renderMode = RenderMode.ScreenSpaceOverlay; Root.sortingOrder = 10; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600, 900); s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; s.matchWidthOrHeight = Game.Mobile ? 1 : .6f; if (Application.isMobilePlatform) s.referenceResolution = new Vector2(1360, 765); g.AddComponent<GraphicRaycaster>();
            var e = new GameObject("Events"); e.AddComponent<EventSystem>(); e.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(); return Root;
        }
        public static RectTransform Box(Transform p, string n = "box") { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); g.layer = 5; return (RectTransform)g.transform; }
        /// Anchor to a corner or edge: ax, ay in 0..1, offset in reference pixels.
        public static RectTransform At(this RectTransform r, float ax, float ay, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
        public static RectTransform Fill(this RectTransform r, float l = 0, float b = 0, float ri = 0, float t = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-ri, -t); return r; }
        public static Image Img(Transform p, Color c, Sprite s = null, bool hit = false) { var r = Box(p, "img"); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; if (s && s.border != Vector4.zero) i.type = Image.Type.Sliced; if (s == Stripes) i.type = Image.Type.Tiled; i.raycastTarget = hit; return i; }
        public static Text Txt(Transform p, string s, int size, Color c, Font f = null, TextAnchor a = TextAnchor.MiddleLeft, bool shadow = false)
        {
            var r = Box(p, "text"); var t = r.gameObject.AddComponent<Text>(); t.font = f ? f : Lib.slim; t.fontSize = size; t.color = c; t.text = s; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = true; if (shadow) { var o = r.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .75f); o.effectDistance = new Vector2(1.5f, -2); } return t;
        }
        public static Button Btn(Transform p, string label, Action act, Color? bg = null, int size = 24, Color? fg = null)
        {
            var i = Img(p, bg ?? Panel2, Round, true); var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1); cb.selectedColor = new Color(1.3f, 1.3f, 1.3f, 1); cb.pressedColor = new Color(.7f, .7f, .7f, 1); cb.disabledColor = new Color(.5f, .5f, .5f, .6f); cb.fadeDuration = .06f; b.colors = cb; b.onClick.AddListener(() => { Au.Play("click", .6f); act?.Invoke(); });
            var t = Txt(i.transform, label, size, fg ?? (bg == Yellow ? Ink : Cream), Lib.fat, TextAnchor.MiddleCenter); t.rectTransform.Fill(8, 2, 8, 2); t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = 10; i.gameObject.AddComponent<Hov>(); return b;
        }
        public static Slider Slide(Transform p, float v, Action<float> f, float min = 0, float max = 1) { var r = Box(p, "slider"); var s = r.gameObject.AddComponent<Slider>(); var bg = Img(r, Panel2, Pill, true); bg.rectTransform.anchorMin = new Vector2(0, .5f); bg.rectTransform.anchorMax = new Vector2(1, .5f); bg.rectTransform.sizeDelta = new Vector2(0, 14); var fa = Box(r); fa.anchorMin = new Vector2(0, .5f); fa.anchorMax = new Vector2(1, .5f); fa.sizeDelta = new Vector2(-4, 14); var fi = Img(fa, Yellow, Pill); fi.rectTransform.sizeDelta = new Vector2(10, 0); var ha = Box(r).Fill(8, 0, 8, 0); var h = Img(ha, Cream, Circle, true); h.rectTransform.sizeDelta = new Vector2(26, 0); h.preserveAspect = true; s.fillRect = fi.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.minValue = min; s.maxValue = max; s.value = v; s.onValueChanged.AddListener(x => f(x)); return s; }
        /// A vertical scrolling list. Returns the content; add children with a fixed height through Row.
        public static RectTransform Scroll(RectTransform host, float gap = 10)
        {
            var v = Box(host, "view").Fill(); v.gameObject.AddComponent<RectMask2D>(); var hit = v.gameObject.AddComponent<Image>(); hit.color = Clear; var c = Box(v, "content"); c.anchorMin = new Vector2(0, 1); c.anchorMax = Vector2.one; c.pivot = new Vector2(.5f, 1); c.sizeDelta = Vector2.zero; var l = c.gameObject.AddComponent<VerticalLayoutGroup>(); l.spacing = gap; l.childControlHeight = l.childControlWidth = true; l.childForceExpandHeight = false; var f = c.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize; var s = host.gameObject.AddComponent<ScrollRect>(); s.viewport = v; s.content = c; s.horizontal = false; s.scrollSensitivity = 34; s.movementType = ScrollRect.MovementType.Clamped; return c;
        }
        public static RectTransform Row(Transform content, float h, Color? bg = null) { RectTransform r; if (bg is Color c) r = Img(content, c, Round).rectTransform; else r = Box(content, "row"); var e = r.gameObject.AddComponent<LayoutElement>(); e.preferredHeight = e.minHeight = h; return r; }
        public static Image Bar(Transform p, Color c, out Image fill) { var b = Img(p, new Color(0, 0, 0, .55f), Pill); fill = Img(b.transform, c, Pill); fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(.5f, 1); fill.rectTransform.offsetMin = new Vector2(2, 2); fill.rectTransform.offsetMax = new Vector2(-2, -2); return b; }
        public static void Set(Image fill, float v) => fill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(.07f, 1, Mathf.Clamp01(v)), 1);
        public static void Wipe(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.transform.SetParent(null); UnityEngine.Object.Destroy(g); } }
        class Hov : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler { float w = 1; public void OnPointerEnter(PointerEventData e) { w = 1.035f; Au.Play("hover", .25f); } public void OnPointerExit(PointerEventData e) => w = 1; public void OnSelect(BaseEventData e) { if (In.padUsed) w = 1.04f; } public void OnDeselect(BaseEventData e) => w = 1; void Update() => transform.localScale = Vector3.one * U.Damp(transform.localScale.x, w, 18, Time.unscaledDeltaTime); }
    }

    /// Draws the city map: roads, river, route, blips.
    public class MapView : MaskableGraphic
    {
        public Vector2 center; public float scale = .5f, rot; public List<Vector3> route; public static readonly List<(Vector3 p, Color c, int kind)> blips = new(); public bool big;
        static List<Vector2> hwy; readonly UIVertex[] q = new UIVertex[4];
        Vector2 M(float x, float z) { var d = new Vector2(x - center.x, z - center.y) * scale; float s = Mathf.Sin(rot), c = Mathf.Cos(rot); return new Vector2(d.x * c - d.y * s, d.x * s + d.y * c); }
        void Seg(VertexHelper vh, Vector2 a, Vector2 b, float w, Color32 c) { var d = b - a; if (d.sqrMagnitude < .01f) return; var n = new Vector2(-d.y, d.x).normalized * w / 2; for (int i = 0; i < 4; i++) { q[i] = UIVertex.simpleVert; q[i].color = c; } q[0].position = a - n; q[1].position = a + n; q[2].position = b + n; q[3].position = b - n; vh.AddUIVertexQuad(q); }
        void Dot(VertexHelper vh, Vector2 p, float r, Color32 c, int n = 14, float a0 = 0) { int s = vh.currentVertCount; var v = UIVertex.simpleVert; v.color = c; v.position = p; vh.AddVert(v); for (int i = 0; i < n; i++) { float a = a0 + i * Mathf.PI * 2 / n; v.position = p + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r; vh.AddVert(v); } for (int i = 0; i < n; i++) vh.AddTriangle(s, s + 1 + i, s + 1 + (i + 1) % n); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (Map.streets.Count == 0) return; if (hwy == null) { hwy = new(); for (int i = 0; i <= 90; i++) { Map.LoopAt(i / 90f * Map.LoopLen, out var p, out _); hwy.Add(new Vector2(p.x, p.z)); } } float k = scale; var r = Map.RiverPts; for (int i = 0; i + 1 < r.Length; i++) { Seg(vh, M(r[i].x, r[i].y), M(r[i + 1].x, r[i + 1].y), 125 * k, new Color32(60, 110, 150, 255)); Dot(vh, M(r[i].x, r[i].y), 62 * k, new Color32(60, 110, 150, 255)); }
            var ew = Mathf.Max(1.5f, 10 * k); foreach (var s in Map.streets) Seg(vh, s.ns ? M(s.c, s.a) : M(s.a, s.c), s.ns ? M(s.c, s.b) : M(s.b, s.c), Mathf.Max(big ? 1.5f : 2.5f, (s.major ? 15 : 9) * k), s.major ? new Color32(150, 162, 182, 255) : new Color32(92, 104, 126, 255)); for (int i = 0; i + 1 < hwy.Count; i++) Seg(vh, M(hwy[i].x, hwy[i].y), M(hwy[i + 1].x, hwy[i + 1].y), Mathf.Max(4, 26 * k), new Color32(214, 150, 62, 255));
            if (route != null) for (int i = 0; i + 1 < route.Count; i++) Seg(vh, M(route[i].x, route[i].z), M(route[i + 1].x, route[i + 1].z), big ? 5 : 6.5f, new Color32(86, 196, 255, 255)); var half = rectTransform.rect.size / 2 - Vector2.one * 14;
            foreach (var b in blips) { var p = M(b.p.x, b.p.z); if (!big && b.kind > 0) { float R = Mathf.Min(half.x, half.y); if (p.magnitude > R) p = p.normalized * R; } float z = b.kind == 2 ? 11 : b.kind == 1 ? 8 : 5; Dot(vh, p, z + 2.5f, new Color32(10, 14, 20, 255), b.kind == 2 ? 4 : 14); Dot(vh, p, z, b.c, b.kind == 2 ? 4 : 14); }
            var me = World.I ? World.I.focus : Vector3.zero; float yaw = Hud.Heading * Mathf.Deg2Rad; var c = M(me.x, me.z); float a = yaw - rot; Vector2 D(float an, float l) => c + new Vector2(Mathf.Sin(a + an), Mathf.Cos(a + an)) * l; int st = vh.currentVertCount; foreach (var (sz, col) in new[] { (1.45f, new Color32(10, 14, 20, 255)), (1f, new Color32(255, 80, 60, 255)) }) { st = vh.currentVertCount; var v = UIVertex.simpleVert; v.color = col; v.position = D(0, 14 * sz); vh.AddVert(v); v.position = D(2.5f, 11 * sz); vh.AddVert(v); v.position = D(Mathf.PI, 4 * sz); vh.AddVert(v); v.position = D(-2.5f, 11 * sz); vh.AddVert(v); vh.AddTriangle(st, st + 1, st + 2); vh.AddTriangle(st, st + 2, st + 3); }
        }
    }

    [DefaultExecutionOrder(-50)]
    /// Everybody talking. Lines are "who: what they said"; press Use to hurry them along.
    public class Talk : MonoBehaviour
    {
        public static Talk I; class Ln { public string who, text; public string[] parts; public AudioClip[] voice; public float[] at, len; public int[] from; public int saying = -1; public bool any; } readonly Queue<Ln> q = new(); Ln cur; float t, dur, wait; int shown; bool reveal, held; public bool Speaking => cur != null || q.Count > 0 || picking; float late; RectTransform box, opts; Image face, bg; Text name_, body, hint; CanvasGroup cg; bool picking; public int picked = -1; float autoPick; public static bool fast;
        public static Talk Make(Transform ui)
        {
            var r = Ui.Box(ui, "talk").At(.5f, 0, 0, 34, 860, 132); var k = I = r.gameObject.AddComponent<Talk>(); k.box = r; k.cg = r.gameObject.AddComponent<CanvasGroup>(); k.cg.blocksRaycasts = true; k.bg = Ui.Img(r, Ui.Panel, Ui.Round); k.bg.rectTransform.Fill(58); var f = Ui.Img(r, Ui.Panel2, Ui.Circle); f.rectTransform.At(0, .5f, -8, 6, 142, 142); k.face = Ui.Img(f.transform, Color.white); k.face.rectTransform.Fill(4, 4, 4, 4); k.face.preserveAspect = true; k.name_ = Ui.Txt(r, "", 25, Ui.Yellow, Lib.fat); k.name_.rectTransform.At(0, 1, 148, -9, 600, 32); k.body = Ui.Txt(r, "", 26, Ui.Cream, Lib.slim, TextAnchor.UpperLeft); k.body.rectTransform.Fill(148, 8, 22, 42); k.body.lineSpacing = .92f; k.hint = Ui.Txt(r, "", 17, Ui.Dim, Lib.bold, TextAnchor.LowerRight); k.hint.rectTransform.At(1, 0, -14, 6, 200, 22);
            k.opts = Ui.Box(ui, "choices").At(.5f, 0, 0, 178, 860, 10); var l = k.opts.gameObject.AddComponent<VerticalLayoutGroup>(); l.spacing = 8; l.childAlignment = TextAnchor.LowerCenter; l.childControlHeight = l.childControlWidth = true; l.childForceExpandHeight = false; k.opts.pivot = new Vector2(.5f, 0); k.opts.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; return k;
        }
        public static void Say(string script) { if (!I) return; foreach (var raw in script.Split('\n')) { var s = raw.Trim(); if (s.Length == 0) continue; int c = s.IndexOf(':'); if (c < 1 || c > 9) { I.q.Enqueue(I.New("you", s)); continue; } I.q.Enqueue(I.New(s.Substring(0, c).Trim(), s.Substring(c + 1).Trim())); } }
        /// A bar in a script splits a line into pieces that were recorded separately, so "Got a sedan down.| Outside KwikTrek." needs no recording of its own.
        Ln New(string who, string text) { var l = new Ln { who = who, parts = text.Split('|') }; l.text = string.Concat(l.parts); int n = l.parts.Length; l.voice = new AudioClip[n]; l.at = new float[n]; l.len = new float[n]; l.from = new int[n]; foreach (var p in l.parts) Voice.Warm(who, p); return l; }
        /// A throwaway line: only shown if nobody else is talking.
        public static void Bark(string who, string text) { if (I && !I.Speaking) Say(who + ": " + text); }
        public static void Hush() { if (!I) return; I.q.Clear(); if (I.cur != null) I.End(); }
        void End() { foreach (var p in Person.all) if (p.id == cur.who) p.talking = false; Au.Shut(); foreach (var v in cur.voice) if (v) Voice.Done(v); cur = null; if (q.Count == 0) t = 0; }
        public static IEnumerator Run(string script) { Say(script); while (I.Speaking) yield return null; }
        public static IEnumerator Choose(params string[] o)
        {
            I.picking = true; I.picked = -1; I.autoPick = 0; Ui.Wipe(I.opts); for (int i = 0; i < o.Length; i++) { int k = i; var b = Ui.Btn(I.opts, (In.touch || In.padUsed ? "" : $"<color=#ffc933>{i + 1}</color>   ") + o[i], () => I.picked = k, new Color(.09f, .12f, .17f, .97f), 23); b.gameObject.AddComponent<LayoutElement>().preferredHeight = 50; if (i == 0 && In.padUsed) EventSystem.current.SetSelectedGameObject(b.gameObject); }
            Game.I.Cursor(true); while (I.picked < 0) { if (In.choice >= 0 && In.choice < o.Length) I.picked = In.choice; if (fast && (I.autoPick += Time.unscaledDeltaTime) > .3f) I.picked = 0; yield return null; }
            Ui.Wipe(I.opts); I.picking = false; Game.I.Cursor(false); Au.Play("click"); Say("joe: " + o[I.picked].Split(new[] { "  (" }, StringSplitOptions.None)[0]); while (I.Speaking) yield return null;
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; bool still = Time.timeScale == 0 && !fast; if (still != held) Au.Hold(held = still); if (still) return; if (cur == null && q.Count > 0 && (fast || Voice.Ready(q.Peek().who, q.Peek().parts) || (late += dt) > 2.5f)) { late = 0; cur = q.Dequeue(); t = 0; shown = 0; reveal = false; wait = 0; float at = 0; int ch = 0; for (int i = 0; i < cur.parts.Length; i++) { var p = cur.parts[i]; var v = cur.voice[i] = Voice.Get(cur.who, p); cur.any |= v; cur.at[i] = at; cur.from[i] = ch; cur.len[i] = v ? v.length : p.Length / 46f + (i == cur.parts.Length - 1 ? 0 : .1f); at += cur.len[i] + (v ? .06f : 0); ch += p.Length; } dur = at + (cur.any ? .32f : 1.15f + cur.text.Length * .022f); if (fast) dur = .15f; var c = Cast.All.TryGetValue(cur.who, out var cc) ? cc : ("", 1f, "#ffffff"); name_.text = c.Item1; name_.color = U.Hex(c.Item3); var fs = Lib.Face(cur.who == "santa" ? "joe" : cur.who); face.transform.parent.gameObject.SetActive(fs && cur.who != "santa"); face.sprite = fs; if (cur.who is "cow" or "goose" or "dog") Au.Play(cur.who == "cow" ? "moo" : cur.who == "dog" ? "bark" : "goose", .5f); }
            if (cur != null)
            {
                // browsers unpack sound in their own time: give them a moment before the first word
                if (cur.any && t == 0 && wait < 1.2f && !fast && Array.Exists(cur.voice, v => v && v.loadState == AudioDataLoadState.Loading)) { wait += dt; return; }
                t += dt; int k = 0; while (k + 1 < cur.parts.Length && t >= cur.at[k + 1]) k++; if (k != cur.saying) { cur.saying = k; if (cur.voice[k] && !fast) Au.Speak(cur.voice[k]); }
                float into = t - cur.at[k]; int n = reveal ? cur.text.Length : Mathf.Min(cur.text.Length, cur.from[k] + (int)Mathf.Min(cur.parts[k].Length, cur.voice[k] ? cur.parts[k].Length * into / Mathf.Max(.3f, cur.len[k] * .86f) + 2 : into * 46)); if (n > shown) { if (!cur.voice[k] && cur.who != "you" && char.IsLetter(cur.text[n - 1]) && !(cur.who is "cow" or "goose" or "dog") && Voice.Spoken(cur.parts[k]).Length > 0) Au.Babble(Cast.All.TryGetValue(cur.who, out var c) ? c.pitch : 1); shown = n; } body.text = cur.text.Substring(0, n) + (n < cur.text.Length ? "<color=#00000000>" + cur.text.Substring(n) + "</color>" : ""); bool full = n >= cur.text.Length, mute = cur.voice[k] ? into > cur.len[k] - .08f : full; foreach (var p in Person.all) if (p.id == cur.who) p.talking = !mute; hint.text = In.touch ? "tap ▸" : In.Key(Act.Use) + " ▸";
                if (t > .15f && !picking && (In.Down(Act.Next) || In.Down(Act.Use) && !Hud.HasPrompt)) { if (!full) reveal = true; else t = dur + 1; In.Eat = true; } if (t > dur) End();
            }
            cg.alpha = Mathf.MoveTowards(cg.alpha, cur != null ? 1 : 0, dt * 8); box.anchoredPosition = new Vector2(0, Mathf.Lerp(14, 34, cg.alpha));
        }
    }
}
