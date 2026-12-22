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
            var g = new GameObject("UI"); Root = g.AddComponent<Canvas>(); if (Game.Batch) { Root.renderMode = RenderMode.ScreenSpaceCamera; Root.planeDistance = .2f; } else Root.renderMode = RenderMode.ScreenSpaceOverlay; Root.sortingOrder = 10; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600, 900); s.screenMatchMode = Game.Mobile ? CanvasScaler.ScreenMatchMode.Expand : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; s.matchWidthOrHeight = Game.Mobile ? 1 : .6f; if (Application.isMobilePlatform) s.referenceResolution = new Vector2(1360, 765); g.AddComponent<GraphicRaycaster>();
            var e = new GameObject("Events"); var es = e.AddComponent<EventSystem>(); if (Application.isMobilePlatform) es.pixelDragThreshold = Mathf.Max(10, Mathf.Min(Screen.width, Screen.height) / 45);     /* a thumb is never still */ Nav(e.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>()); return Root;
        }
        // Unity moves the selection with the right stick too, which is for scrolling and the map in here. And when somebody asks Joe a question on the
        // road, the left stick is busy steering, so only the D-pad picks an answer.
        static UnityEngine.InputSystem.UI.InputSystemUIInputModule nav; static UnityEngine.InputSystem.InputActionReference sticks, dpad;
        static void Nav(UnityEngine.InputSystem.UI.InputSystemUIInputModule m)
        {
            nav = m; var a = ScriptableObject.CreateInstance<UnityEngine.InputSystem.InputActionAsset>(); var map = new UnityEngine.InputSystem.InputActionMap("menus"); UnityEngine.InputSystem.InputActionSetupExtensions.AddActionMap(a, map); UnityEngine.InputSystem.InputActionReference R(string n, bool stick)
            {
                var x = UnityEngine.InputSystem.InputActionSetupExtensions.AddAction(map, n, UnityEngine.InputSystem.InputActionType.Value, null, null, null, null, "Vector2"); UnityEngine.InputSystem.InputActionSetupExtensions.AddBinding(x, "<Gamepad>/dpad"); if (stick) UnityEngine.InputSystem.InputActionSetupExtensions.AddBinding(x, "<Gamepad>/leftStick");
                UnityEngine.InputSystem.InputActionSetupExtensions.AddCompositeBinding(x, "2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow"); return UnityEngine.InputSystem.InputActionReference.Create(x);
            }
            sticks = R("sticks", true); dpad = R("dpad", false); m.move = sticks;
        }
        public static void Steering(bool on) { var want = on ? dpad : sticks; if (nav && nav.move != want) nav.move = want; }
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
            var i = Img(p, bg ?? Panel2, Round, true); if (Game.Mobile) i.raycastPadding = Vector4.one * -4; var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1); cb.selectedColor = new Color(1.3f, 1.3f, 1.3f, 1); cb.pressedColor = new Color(.7f, .7f, .7f, 1); cb.disabledColor = new Color(.5f, .5f, .5f, .6f); cb.fadeDuration = .06f; b.colors = cb; b.onClick.AddListener(() => { Au.Play("click", .6f); act?.Invoke(); });
            var t = Txt(i.transform, label, size, fg ?? (bg == Yellow ? Ink : Cream), Lib.fat, TextAnchor.MiddleCenter); t.rectTransform.Fill(8, 2, 8, 2); t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = 10; i.gameObject.AddComponent<Hov>(); return b;
        }
        public static Slider Slide(Transform p, float v, Action<float> f, float min = 0, float max = 1) { var r = Box(p, "slider"); var s = r.gameObject.AddComponent<Slider>(); var bg = Img(r, Panel2, Pill, true); bg.pixelsPerUnitMultiplier = 4.4f; bg.rectTransform.anchorMin = new Vector2(0, .5f); bg.rectTransform.anchorMax = new Vector2(1, .5f); bg.rectTransform.sizeDelta = new Vector2(0, 14); var fa = Box(r); fa.anchorMin = new Vector2(0, .5f); fa.anchorMax = new Vector2(1, .5f); fa.sizeDelta = new Vector2(-4, 14); var fi = Img(fa, Yellow, Pill); fi.pixelsPerUnitMultiplier = 4.4f; fi.rectTransform.sizeDelta = new Vector2(10, 0); var ha = Box(r).Fill(8, 0, 8, 0); var h = Img(ha, Cream, Circle, true); h.rectTransform.sizeDelta = new Vector2(26, 0); h.preserveAspect = true; s.fillRect = fi.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.minValue = min; s.maxValue = max; s.value = v; s.onValueChanged.AddListener(x => f(x)); r.gameObject.AddComponent<Hov>().on = bg.gameObject; var cb = s.colors; cb.selectedColor = Yellow; s.colors = cb; if (Game.Mobile) { bg.raycastPadding = new Vector4(-10, -18, -10, -18); h.raycastPadding = Vector4.one * -12; } return s; }
        /// A vertical scrolling list. Returns the content; add children with a fixed height through Row.
        public static RectTransform Scroll(RectTransform host, float gap = 10)
        {
            var v = Box(host, "view").Fill(); v.gameObject.AddComponent<RectMask2D>(); var hit = v.gameObject.AddComponent<Image>(); hit.color = Clear; var c = Box(v, "content"); c.anchorMin = new Vector2(0, 1); c.anchorMax = Vector2.one; c.pivot = new Vector2(.5f, 1); c.sizeDelta = Vector2.zero; var l = c.gameObject.AddComponent<VerticalLayoutGroup>(); l.spacing = gap; l.childControlHeight = l.childControlWidth = true; l.childForceExpandHeight = false; var f = c.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize; var s = host.gameObject.AddComponent<ScrollRect>(); s.viewport = v; s.content = c; s.horizontal = false; s.scrollSensitivity = 34; s.movementType = ScrollRect.MovementType.Clamped; return c;
        }
        public static RectTransform Row(Transform content, float h, Color? bg = null) { RectTransform r; if (bg is Color c) r = Img(content, c, Round).rectTransform; else r = Box(content, "row"); var e = r.gameObject.AddComponent<LayoutElement>(); e.preferredHeight = e.minHeight = h; return r; }
        public static Image Bar(Transform p, Color c, out Image fill) { var b = Img(p, new Color(0, 0, 0, .55f), Pill); b.pixelsPerUnitMultiplier = 5.6f; fill = Img(b.transform, c, Pill); fill.pixelsPerUnitMultiplier = 9; fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(.5f, 1); fill.rectTransform.offsetMin = new Vector2(2, 2); fill.rectTransform.offsetMax = new Vector2(-2, -2); return b; }
        public static void Set(Image fill, float v) => fill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(.07f, 1, Mathf.Clamp01(v)), 1);
        public static void Wipe(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.transform.SetParent(null); UnityEngine.Object.Destroy(g); } }
        class Hov : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler { public GameObject on; float w = 1; public void OnPointerEnter(PointerEventData e) { w = 1.035f; Au.Play("hover", .25f); } public void OnPointerExit(PointerEventData e) => w = 1; public void OnSelect(BaseEventData e) { sel = true; if (In.padUsed) Show(); } public void OnDeselect(BaseEventData e) { sel = false; w = 1; } bool sel; Outline ring;
            void Update() { bool lit = sel && In.padUsed; if (ring ? ring.enabled != lit : lit) { if (!ring) { ring = (on ? on : gameObject).AddComponent<Outline>(); ring.effectColor = Cream; ring.effectDistance = new Vector2(3.5f, 3.5f); } ring.enabled = lit; } transform.localScale = Vector3.one * U.Damp(transform.localScale.x, lit ? 1.04f : w, 18, Time.unscaledDeltaTime); }
            /// A controller has no finger to scroll with, so the list follows whatever is picked.
            void Show() { var s = GetComponentInParent<ScrollRect>(); if (!s) return; var v = s.viewport; var r = (RectTransform)transform; float up = v.InverseTransformPoint(r.TransformPoint(new Vector3(0, r.rect.yMax))).y + 60 - v.rect.yMax, dn = v.rect.yMin - v.InverseTransformPoint(r.TransformPoint(new Vector3(0, r.rect.yMin))).y + 60; float d = up > 0 ? -up : dn > 0 ? dn : 0; if (d != 0) { var c = s.content; c.anchoredPosition = new Vector2(c.anchoredPosition.x, Mathf.Clamp(c.anchoredPosition.y + d, 0, Mathf.Max(0, c.rect.height - v.rect.height))); } }
        }
        public static Selectable first;
        /// With a controller in hand something always has to be picked, and it has to be in whatever is on top.
        public static void Keep()
        {
            var es = EventSystem.current; if (!In.padUsed || !es) return; var now = es.currentSelectedGameObject; if (!In.uiMode) { if (now) es.SetSelectedGameObject(null); return; }
            Transform top = null; Transform Top(Transform p) { for (int i = p.childCount - 1; i >= 0; i--) { var t = p.GetChild(i); if (t.gameObject.activeSelf && !t.GetComponent<Hud>() && t.GetComponentInChildren<Selectable>()) return t; } return null; }
            top = Top(Root.transform); if (top && top.GetComponent<Menu>()) top = Top(top); if (!top || now && now.activeInHierarchy && now.transform.IsChildOf(top)) return;
            var s = first && first.isActiveAndEnabled && first.transform.IsChildOf(top) ? first : null; if (!s) foreach (var x in top.GetComponentsInChildren<Selectable>()) if (x.interactable) { s = x; if (x.name != "close") break; } if (s) es.SetSelectedGameObject(s.gameObject);
        }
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
            vh.Clear(); if (Map.streets.Count == 0) return; if (hwy == null) { hwy = new(); for (int i = 0; i <= 90; i++) { Map.LoopAt(i / 90f * Map.LoopLen, out var p, out _); hwy.Add(new Vector2(p.x, p.z)); } } float k = scale; var r = Map.RiverPts; float W = big ? 1e9f : rectTransform.rect.width * .75f / k; bool In(float ax, float az, float bx, float bz, float pad) => Mathf.Min(ax, bx) - pad < center.x + W && Mathf.Max(ax, bx) + pad > center.x - W && Mathf.Min(az, bz) - pad < center.y + W && Mathf.Max(az, bz) + pad > center.y - W;      // the rest of Tulsa is behind the frame anyway
            for (int i = 0; i + 1 < r.Length; i++) { if (!In(r[i].x, r[i].y, r[i + 1].x, r[i + 1].y, 70)) continue; Seg(vh, M(r[i].x, r[i].y), M(r[i + 1].x, r[i + 1].y), 125 * k, new Color32(60, 110, 150, 255)); Dot(vh, M(r[i].x, r[i].y), 62 * k, new Color32(60, 110, 150, 255)); }
            var ew = Mathf.Max(1.5f, 10 * k); foreach (var s in Map.streets) if (s.ns ? In(s.c, s.a, s.c, s.b, 12) : In(s.a, s.c, s.b, s.c, 12)) Seg(vh, s.ns ? M(s.c, s.a) : M(s.a, s.c), s.ns ? M(s.c, s.b) : M(s.b, s.c), Mathf.Max(big ? 1.5f : 2.5f, (s.major ? 15 : 9) * k), s.major ? new Color32(150, 162, 182, 255) : new Color32(92, 104, 126, 255)); for (int i = 0; i + 1 < hwy.Count; i++) if (In(hwy[i].x, hwy[i].y, hwy[i + 1].x, hwy[i + 1].y, 20)) Seg(vh, M(hwy[i].x, hwy[i].y), M(hwy[i + 1].x, hwy[i + 1].y), Mathf.Max(4, 26 * k), new Color32(214, 150, 62, 255));
            if (route != null) for (int i = 0; i + 1 < route.Count; i++) Seg(vh, M(route[i].x, route[i].z), M(route[i + 1].x, route[i + 1].z), big ? 5 : 6.5f, new Color32(86, 196, 255, 255)); var half = rectTransform.rect.size / 2 - Vector2.one * 14;
            foreach (var b in blips) { var p = M(b.p.x, b.p.z); if (!big && b.kind > 0) { float R = Mathf.Min(half.x, half.y); if (p.magnitude > R) p = p.normalized * R; } float z = b.kind == 2 ? 11 : b.kind == 1 ? 8 : 5; Dot(vh, p, z + 2.5f, new Color32(10, 14, 20, 255), b.kind == 2 ? 4 : 14); Dot(vh, p, z, b.c, b.kind == 2 ? 4 : 14); }
            var me = World.I ? World.I.focus : Vector3.zero; float yaw = Hud.Heading * Mathf.Deg2Rad; var c = M(me.x, me.z); float a = yaw - rot; Vector2 D(float an, float l) => c + new Vector2(Mathf.Sin(a + an), Mathf.Cos(a + an)) * l; int st = vh.currentVertCount; foreach (var (sz, col) in new[] { (1.45f, new Color32(10, 14, 20, 255)), (1f, new Color32(255, 80, 60, 255)) }) { st = vh.currentVertCount; var v = UIVertex.simpleVert; v.color = col; v.position = D(0, 14 * sz); vh.AddVert(v); v.position = D(2.5f, 11 * sz); vh.AddVert(v); v.position = D(Mathf.PI, 4 * sz); vh.AddVert(v); v.position = D(-2.5f, 11 * sz); vh.AddVert(v); vh.AddTriangle(st, st + 1, st + 2); vh.AddTriangle(st, st + 2, st + 3); }
        }
    }

    [DefaultExecutionOrder(-50)]
    /// Everybody talking. Lines are "who: what they said"; press Use to hurry them along.
    public class Talk : MonoBehaviour
    {
        public static Talk I; class Ln { public string who, text; public string[] parts; public AudioClip[] voice; public int[] from; } readonly Queue<Ln> q = new(); Ln cur; bool reveal, held; public bool Speaking => cur != null || q.Count > 0 || picking; RectTransform box, opts; Image face, bg; Text name_, body, hint; CanvasGroup cg; bool picking; int asked; public static bool Picking => I && I.picking; public int picked = -1; float autoPick; public static bool fast;
        public static Talk Make(Transform ui)
        {
            var r = Ui.Box(ui, "talk").At(.5f, 0, 0, 34, 860, 132); var k = I = r.gameObject.AddComponent<Talk>(); k.box = r; k.cg = r.gameObject.AddComponent<CanvasGroup>(); k.cg.blocksRaycasts = true; k.bg = Ui.Img(r, Ui.Panel, Ui.Round); k.bg.rectTransform.Fill(58); var f = Ui.Img(r, Ui.Panel2, Ui.Circle); f.rectTransform.At(0, .5f, -8, 6, 142, 142); k.face = Ui.Img(f.transform, Color.white); k.face.rectTransform.Fill(4, 4, 4, 4); k.face.preserveAspect = true; k.name_ = Ui.Txt(r, "", 25, Ui.Yellow, Lib.fat); k.name_.rectTransform.At(0, 1, 148, -9, 600, 32); k.body = Ui.Txt(r, "", 26, Ui.Cream, Lib.slim, TextAnchor.UpperLeft); k.body.rectTransform.Fill(148, 8, 22, 42); k.body.lineSpacing = .92f; k.hint = Ui.Txt(r, "", 17, Ui.Dim, Lib.bold, TextAnchor.LowerRight); k.hint.rectTransform.At(1, 0, -14, 6, 200, 22);
            k.opts = Ui.Box(ui, "choices").At(.5f, 0, 0, 178, 860, 10); var l = k.opts.gameObject.AddComponent<VerticalLayoutGroup>(); l.spacing = 8; l.childAlignment = TextAnchor.LowerCenter; l.childControlHeight = l.childControlWidth = true; l.childForceExpandHeight = false; k.opts.pivot = new Vector2(.5f, 0); k.opts.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; return k;
        }
        public static void Say(string script) { if (!I) return; foreach (var raw in script.Split('\n')) { var s = raw.Trim(); if (s.Length == 0) continue; int c = s.IndexOf(':'); if (c < 1 || c > 9) { I.q.Enqueue(I.New("you", s)); continue; } I.q.Enqueue(I.New(s.Substring(0, c).Trim(), s.Substring(c + 1).Trim())); } }
        /// A bar in a script splits a line into pieces that were recorded separately, so "Got a sedan down.| Outside KwikTrek." needs no recording of its own.
        Ln New(string who, string text) { var l = new Ln { who = who, parts = text.Split('|') }; l.text = string.Concat(l.parts); int n = l.parts.Length; l.voice = new AudioClip[n]; l.from = new int[n]; int ch = 0; for (int i = 0; i < n; i++) { l.from[i] = ch; ch += l.parts[i].Length; } foreach (var p in l.parts) Voice.Warm(who, p); return l; }
        /// A throwaway line: only shown if nobody else is talking.
        public static void Bark(string who, string text) { if (I && !I.Speaking) Say(who + ": " + text); }
        /// Stop talking. Whoever was mid-word fades out, and there is a breath before anybody else starts.
        public static void Hush() { if (!I) return; I.q.Clear(); if (I.cur != null) I.End(true); }
        /// Something new to say that matters more than the lines still waiting. Nobody gets cut off for it unless they have a lot left.
        public static void Next(string script) { if (!I) return; I.q.Clear(); if (I.cur != null) { if (I.Left > 3.2f || I.reveal) I.End(true); else I.last = true; } Say(script); }
        public static IEnumerator Run(string script) { Say(script); while (I.Speaking) yield return null; }
        /// Forget the question. The answers go away and whoever was waiting for one gets nothing.
        public static void Drop() { if (!Picking) return; I.asked++; I.picking = false; I.picked = -1; Ui.Wipe(I.opts); }
        /// Leaves the answer in picked, or -1 if the question was dropped.
        public static IEnumerator Choose(params string[] o)
        {
            int me = ++I.asked; I.picking = true; I.picked = -1; I.autoPick = 0; Ui.Wipe(I.opts); for (int i = 0; i < o.Length; i++) { int k = i; var b = Ui.Btn(I.opts, (In.touch || In.padUsed ? "" : $"<color=#ffc933>{i + 1}</color>   ") + o[i], () => I.picked = k, new Color(.09f, .12f, .17f, .97f), 23); b.gameObject.AddComponent<LayoutElement>().preferredHeight = In.touch ? 68 : 50; if (i == 0 && In.padUsed) EventSystem.current.SetSelectedGameObject(b.gameObject); }
            Game.I.Cursor(true); while (me == I.asked && I.picked < 0) { if (!Game.I.Paused && In.choice >= 0 && In.choice < o.Length) I.picked = In.choice; if (fast && (I.autoPick += Time.unscaledDeltaTime) > .3f) I.picked = 0; yield return null; }
            if (me != I.asked) yield break; Ui.Wipe(I.opts); I.picking = false; Game.I.Cursor(false); Au.Play("click"); Say("joe: " + o[I.picked].Split(new[] { " (" }, StringSplitOptions.None)[0]); while (I.Speaking) yield return null;
        }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); bool still = Time.timeScale == 0 && !fast; if (still != held) Au.Hold(held = still); if (Game.I.Paused && !fast) cg.alpha = 0; if (still) return; rest -= dt;
            if (cur == null && q.Count > 0 && rest <= 0) { Sweep(); if (fast || Voice.Ready(q.Peek().who, q.Peek().parts) || (late += dt) > 5) Begin(q.Dequeue()); }
            if (cur != null) Speak(dt);
            cg.alpha = Mathf.MoveTowards(cg.alpha, cur != null ? 1 : 0, dt * 8); if (cur != null) { string hs = In.touch ? "tap ▸" : Hud.HasPrompt && !picking ? "" : In.Key(Act.Use) + " ▸"; if (hint.text != hs) hint.text = hs; } box.anchoredPosition = new Vector2(0, Mathf.Lerp(14, 34, cg.alpha));
        }

        // One voice at a time. What happens next hangs on the sound itself having ended, not on a stopwatch: slow computers, late downloads and
        // hiccups all used to let the next line start on top of the last one.
        int k; float into, len, rest, late; bool gap, last, any; readonly List<AudioClip> done = new(); int shown; public static int overlaps;
        float Left => cur == null ? 0 : Mathf.Max(0, len - into) + (last || k + 1 >= cur.parts.Length ? 0 : 9);
        void Sweep() { foreach (var c in done) if (c) Voice.Done(c); done.Clear(); }
        void Begin(Ln l)
        {
            late = 0; cur = l; k = -1; shown = 0; gap = last = reveal = any = false; for (int i = 0; i < l.parts.Length; i++) { l.voice[i] = fast ? null : Voice.Get(l.who, l.parts[i]); any |= l.voice[i]; }
            var c = Cast.All.TryGetValue(l.who, out var cc) ? cc : ("", 1f, "#ffffff"); name_.text = c.Item1 == "" ? "" : Cast.Name(l.who); name_.color = U.Hex(c.Item3); var fs = Lib.Face(l.who == "santa" ? "joe" : l.who); face.transform.parent.gameObject.SetActive(fs && l.who != "santa"); face.sprite = fs; body.text = ""; Part(0);
        }
        /// How long people wait after saying this.
        static float Breath(string s) { s = s.TrimEnd(' ', '"', '\'', '*', ')'); return s.Length == 0 ? .1f : s.EndsWith("...") ? .42f : s[^1] is '.' or '!' or '?' ? .30f : s[^1] is ',' or ':' or ';' or '-' ? .14f : .06f; }
        void Part(int i)
        {
            k = i; into = 0; gap = false; var v = cur.voice[i]; string who = cur.who, p = cur.parts[i]; if (v && !fast) { len = v.length; if (Au.Talking) { overlaps++; Debug.Log("INFO overlap"); } Au.Speak(v); foreach (var x in Person.all) if (x.id == who && !x.crowd) x.talking = true; return; }
            string snd = who is "cow" ? "moo" : who == "dog" ? "bark" : who == "goose" ? "goose" : null; if (snd != null && i == 0) Au.Play(snd, .5f); bool end = i == cur.parts.Length - 1; len = fast ? .1f : p.Length / 46f + (!end ? .1f : any ? .1f : .85f + cur.text.Length * .022f); if (snd != null && !fast) len = Mathf.Max(len, Lib.Clip(snd).length); foreach (var x in Person.all) if (x.id == who && !x.crowd) x.talking = snd == null;
        }
        void Speak(float dt)
        {
            into += dt; var v = cur.voice[k]; string p = cur.parts[k]; bool over;
            if (gap) over = into >= len; else if (v && !fast) { float at = Au.Heard; if (at > 0) into = at; over = into > .2f && !Au.Talking || into > len + 1.2f; } else over = into >= len;
            if (!gap) { int n = reveal ? cur.text.Length : Mathf.Min(cur.text.Length, cur.from[k] + (int)Mathf.Min(p.Length, v ? p.Length * into / Mathf.Max(.3f, len * .9f) + 2 : into * 46)); if (n > shown) { if (!v && !any && !fast && cur.who != "you" && char.IsLetter(cur.text[n - 1]) && !(cur.who is "cow" or "goose" or "dog") && Voice.Spoken(p).Length > 0) Au.Babble(Cast.All.TryGetValue(cur.who, out var c) ? c.pitch : 1); shown = n; body.text = cur.text.Substring(0, n) + (n < cur.text.Length ? "<color=#00000000>" + cur.text.Substring(n) + "</color>" : ""); } if (!v && into * 46 > p.Length || v && into > len - .1f) Quiet(); }
            if (!picking && (into > .15f || k > 0) && (In.Down(Act.Next) || In.Down(Act.Use) && !Hud.HasPrompt)) { In.Eat = true; if (shown < cur.text.Length) { reveal = true; shown = 0; } else { End(true); return; } }
            if (!over) return; if (gap) { Part(k + 1); return; } Quiet(); if (k + 1 >= cur.parts.Length || last) { End(false); return; } gap = true; into = 0; len = fast ? 0 : Breath(p);
        }
        /// Is this finger on the words, or is there nothing else on the screen to touch?
        public bool Under(Vector2 p) => !picking && (Game.I.cinema || RectTransformUtility.RectangleContainsScreenPoint(box, p, Game.Batch ? CamRig.Cam : null));
        void Quiet() { foreach (var x in Person.all) if (x.id == cur.who) x.talking = false; }
        void End(bool cut) { Quiet(); foreach (var v in cur.voice) if (v) done.Add(v); Au.Shut(cut); string who = cur.who; cur = null; rest = fast ? 0 : cut ? .34f : q.Count > 0 && q.Peek().who == who ? .36f : .48f; }
    }
}
