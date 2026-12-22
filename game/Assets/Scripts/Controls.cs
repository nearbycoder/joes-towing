using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JoesTowing
{
    public enum Act { Use, Enter, Horn, Lights, Beacon, Camera, Phone, Map, Line, Pause, Next, Radio, Yes }

    /// One place for keyboard, mouse, gamepad and touch.
    public static class In
    {
        public static Vector2 move, look; public static float lever, winch, boomEl, boomYaw, boomExt; public static bool brake, sprint, jump, uiMode; public static bool padUsed, touch, touched, back; static readonly HashSet<Act> down = new(), held = new(), tHeld = new(), tDown = new(); public static bool horn => held.Contains(Act.Horn);
        // the touch overlay and the test driver write here
        public static Vector2 tMove, tLook; public static float tGas, tLever, tWinch, tBoomEl, tBoomYaw, tBoomExt; public static bool tBrake, tJump; public static bool bot; public static Vector2 bMove; public static float bLever, bWinch, bBoomEl, bBoomYaw, bBoomExt; public static bool bBrake; public static readonly HashSet<Act> bDown = new();
        public static bool Held(Act a) => held.Contains(a); public static readonly HashSet<Act> bHeld = new(); public static void Consume() => down.Clear(); static bool swallow; public static void Swallow() => swallow = true;
        public static bool Down(Act a) => down.Contains(a) && !(Eat && a is Act.Use);
        public static void TouchPress(Act a) { tDown.Add(a); } public static void TouchHold(Act a, bool on) { if (on) tHeld.Add(a); else tHeld.Remove(a); }
        public static int choice; /// set when a key press was used up by the dialogue box
        public static bool Eat;
        public static void Read()
        {
            Eat = false; down.Clear(); held.Clear(); move = look = Vector2.zero; lever = winch = boomEl = boomYaw = boomExt = 0; brake = sprint = jump = back = alt = false; tab = 0; choice = -1;
            if (bot && Bot.pad) Bot.Feed(); else if (bot) { move = bMove; lever = bLever; winch = bWinch; boomEl = bBoomEl; boomYaw = bBoomYaw; boomExt = bBoomExt; brake = bBrake; foreach (var a in bDown) down.Add(a); bDown.Clear(); foreach (var a in bHeld) held.Add(a); return; }
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current ?? (Gamepad.all.Count > 0 ? Gamepad.all[0] : null); Who(k, g);
            if (k != null)
            {
                float A(Key n, Key p) => (k[p].isPressed ? 1 : 0) - (k[n].isPressed ? 1 : 0); void D(Key q, Act a) { if (k[q].wasPressedThisFrame) down.Add(a); if (k[q].isPressed) held.Add(a); }
                move = new Vector2(A(UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.D), A(UnityEngine.InputSystem.Key.S, UnityEngine.InputSystem.Key.W)); boomEl = A(UnityEngine.InputSystem.Key.DownArrow, UnityEngine.InputSystem.Key.UpArrow); boomYaw = A(UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.RightArrow); boomExt = A(UnityEngine.InputSystem.Key.LeftBracket, UnityEngine.InputSystem.Key.RightBracket); lever = A(UnityEngine.InputSystem.Key.V, UnityEngine.InputSystem.Key.R); winch = A(UnityEngine.InputSystem.Key.B, UnityEngine.InputSystem.Key.G); brake = k[UnityEngine.InputSystem.Key.Space].isPressed; jump = k[UnityEngine.InputSystem.Key.Space].wasPressedThisFrame; sprint = k[UnityEngine.InputSystem.Key.LeftShift].isPressed;
                D(UnityEngine.InputSystem.Key.E, Act.Use); D(UnityEngine.InputSystem.Key.F, Act.Enter); D(UnityEngine.InputSystem.Key.H, Act.Horn); D(UnityEngine.InputSystem.Key.L, Act.Lights); D(UnityEngine.InputSystem.Key.J, Act.Beacon); D(UnityEngine.InputSystem.Key.C, Act.Camera); D(UnityEngine.InputSystem.Key.Tab, Act.Phone); D(UnityEngine.InputSystem.Key.M, Act.Map); D(UnityEngine.InputSystem.Key.Q, Act.Line); D(UnityEngine.InputSystem.Key.Escape, Act.Pause); D(UnityEngine.InputSystem.Key.Enter, Act.Next); D(UnityEngine.InputSystem.Key.Enter, Act.Yes); D(UnityEngine.InputSystem.Key.Period, Act.Radio); for (int i = 0; i < 4; i++) if (k[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) choice = i;
            }
            if (m != null && !uiMode && !touched) { look = m.delta.ReadValue() * .11f; if (m.leftButton.wasPressedThisFrame) down.Add(Act.Next); }
            if (g != null && padUsed) Pad(g); else boom = false;
            if (touch) { move += tMove; if (Game.Driving) { move.x = Mathf.Sign(tMove.x) * Mathf.Pow(Mathf.Abs(tMove.x), 1.45f); move.y = tGas; } look += tLook; tLook = Vector2.zero; lever += tLever; winch += tWinch; boomEl += tBoomEl; boomYaw += tBoomYaw; boomExt += tBoomExt; brake |= tBrake; jump |= tJump; foreach (var a in tDown) down.Add(a); foreach (var a in tHeld) held.Add(a); sprint |= tMove.magnitude > .92f; } tDown.Clear(); tJump = false;
            move.x = Mathf.Clamp(move.x, -1, 1); move.y = Mathf.Clamp(move.y, -1, 1); lever = Mathf.Clamp(lever, -1, 1); winch = Mathf.Clamp(winch, -1, 1);
            Rumble(); if (swallow) { if (held.Contains(Act.Use)) held.Remove(Act.Use); else swallow = false; }
        }
        // ------------------------------------------------------------------------------------------- controller
        /// Triggers drive, sticks steer and look, bumpers run the winch, the D-pad runs the lift. Left on the D-pad hands the right stick to the boom.
        public static bool boom, alt; public static float Zoom => pad_ != null && pad_.added && padUsed ? Trigger(pad_, 1) - Trigger(pad_, 0) : 0; public static int tab; static bool run, spentA, spentB; static Gamepad pad_;
        static TowTruck Rig { get { var T = TowTruck.Cur; return T && Player.I && (Player.I.InTruck ? Mathf.Abs(T.v.speed) < 4 : !Player.I.inCar && U.FlatDist(T.transform.position, Player.I.Pos) < 18) ? T : null; } }
        public static bool CanBoom { get { var T = Rig; return T && T.def.boom && T.def.cls >= 2; } }
        static void Pad(Gamepad g)
        {
            pad_ = g; void D(UnityEngine.InputSystem.Controls.ButtonControl b, Act a) { if (b.wasPressedThisFrame) down.Add(a); if (b.isPressed) held.Add(a); }
            bool pick = Talk.Picking && !Game.I.Paused && Game.I.playing; Ui.Steering(pick); bool a = g.buttonSouth.isPressed, b = g.buttonEast.isPressed;     // a button that did something in a menu is spent until it comes back up
            if (uiMode) spentA = spentB = true; else { spentA &= a; spentB &= b; } if (!uiMode && !spentA) D(g.buttonSouth, Act.Use); if (pick) spentB &= b; D(g.startButton, Act.Pause); D(g.selectButton, Act.Phone); var r = g.rightStick.ReadValue(); r *= Mathf.Clamp01(r.magnitude * 1.1f);     // small pushes are for aiming, big ones for looking behind you
            if (uiMode && !pick) { back = g.buttonEast.wasPressedThisFrame; alt = g.buttonWest.wasPressedThisFrame; tab = (g.rightShoulder.wasPressedThisFrame ? 1 : 0) - (g.leftShoulder.wasPressedThisFrame ? 1 : 0); look += r * Time.unscaledDeltaTime; return; }
            bool car = Game.Driving; var l = g.leftStick.ReadValue(); float rt = Trigger(g, 1), lt = Trigger(g, 0); D(g.buttonNorth, Act.Enter); D(g.rightStickButton, Act.Camera); winch += (g.rightShoulder.isPressed ? 1 : 0) - (g.leftShoulder.isPressed ? 1 : 0);
            if (car) { move += new Vector2(Mathf.Sign(l.x) * Mathf.Pow(Mathf.Abs(l.x), 1.45f), rt - lt); brake |= b && !spentB; D(g.buttonWest, Act.Horn); D(g.leftStickButton, Act.Lights); run = false; }
            else { move += l; if (g.leftStickButton.wasPressedThisFrame) run = !run; if (l.magnitude < .3f) run = false; sprint |= run || rt > .35f; jump |= g.buttonWest.wasPressedThisFrame; }
            if (pick) { look += new Vector2(r.x * 205, r.y * 125) * Time.unscaledDeltaTime; return; }     // up and down choose an answer while the truck keeps rolling
            var T = Rig; bool can = CanBoom; if (!can) boom = false; if (g.dpad.left.wasPressedThisFrame) { if (can) { boom = !boom; Au.Play("click", .7f); Hud.Toast(boom ? $"{P("RS")} aims the boom" + (T.def.crane ? $",  {P("UD")} makes it longer" : "") : $"{P("RS")} looks around again", Ui.Yellow); } else if (car) down.Add(Act.Radio); }
            if (g.dpad.right.wasPressedThisFrame) down.Add(T && T.lines.Count > 1 ? Act.Line : Act.Beacon); float ud = (g.dpad.up.isPressed ? 1 : 0) - (g.dpad.down.isPressed ? 1 : 0);
            if (boom) { boomEl += r.y; boomYaw += r.x; if (T.def.crane) boomExt += ud; else lever += ud; } else { lever += ud; look += new Vector2(r.x * 205, r.y * 125) * Time.unscaledDeltaTime; }
        }
        /// Android hears about the triggers in three different ways depending on who made the controller, and Unity only listens to one of them.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit, Size = 220)] struct Droid : UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
        {
            [System.Runtime.InteropServices.FieldOffset(12)] public uint keys; [System.Runtime.InteropServices.FieldOffset(96)] public float lt; [System.Runtime.InteropServices.FieldOffset(100)] public float rt; public UnityEngine.InputSystem.Utilities.FourCC format => new('A', 'G', 'C', ' ');
        }
        public static float Trigger(Gamepad g, int side)
        {
            float v = (side == 1 ? g.rightTrigger : g.leftTrigger).ReadValue(); if (g.stateBlock.format != new UnityEngine.InputSystem.Utilities.FourCC('A', 'G', 'C', ' ')) return v < .04f ? 0 : v;
            g.CopyState(out Droid d); v = Mathf.Max(v, side == 1 ? d.rt : d.lt); if ((d.keys >> (side == 1 ? 9 : 8) & 1) != 0) v = Mathf.Max(v, v > .1f ? v : 1); return v < .04f ? 0 : Mathf.Clamp01(v);     // key codes 104 and 105 are L2 and R2
        }
        static float buzz, buzzed; public static void Buzz(float f) => buzz = Mathf.Max(buzz, Mathf.Clamp01(f));
        static void Rumble()
        {
            if (pad_ == null || !pad_.added) return; float b = padUsed && !uiMode && Time.timeScale > 0 ? buzz : 0; var T = TowTruck.Cur; if (b < .12f && padUsed && !uiMode && T && winch > 0) foreach (var l in T.lines) if (l.Attached && l.tension > 0) b = Mathf.Max(b, .05f + .2f * Mathf.Clamp01(l.tension / (l.max * T.pullMul)));
            buzz = Mathf.MoveTowards(buzz, 0, Time.unscaledDeltaTime * 2.2f); if (Mathf.Abs(b - buzzed) < .03f && (b > 0 || buzzed == 0)) return; buzzed = b; pad_.SetMotorSpeeds(b * .8f, b * .5f);
        }
        public static void Still() { buzz = buzzed = 0; if (pad_ != null && pad_.added) pad_.SetMotorSpeeds(0, 0); }
        // The buttons are drawn into JoeSymbols.ttf by assets/pad.py, so any text can have them.
        static readonly string[] icons = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "LS", "RS", "UP", "DOWN", "LEFT", "RIGHT", "UD", "VIEW", "MENU" }, tint = { "#7cc84a", "#ff6250", "#56aaff", "#ffc933" };
        public static char Icon(string n) => (char)(0xE001 + System.Array.IndexOf(icons, n)); public static bool IsIcon(char c) => c >= 0xE001 && c < 0xE001 + icons.Length;
        public static string P(string n) { int i = System.Array.IndexOf(icons, n); return i < 4 ? $"<color={tint[i]}>{Icon(n)}</color>" : $"<color=#fff6e0>{Icon(n)}</color>"; }
        /// Is the button on this icon being used right now?
        public static bool Lit(char c)
        {
            var g = pad_; if (g == null || !g.added || !IsIcon(c)) return false; return icons[c - 0xE001] switch { "A" => g.buttonSouth.isPressed, "B" => g.buttonEast.isPressed, "X" => g.buttonWest.isPressed, "Y" => g.buttonNorth.isPressed, "LB" => g.leftShoulder.isPressed, "RB" => g.rightShoulder.isPressed, "LT" => Trigger(g, 0) > .1f, "RT" => Trigger(g, 1) > .1f, "LS" => g.leftStick.ReadValue().magnitude > .2f, "RS" => g.rightStick.ReadValue().magnitude > .2f, "UP" => g.dpad.up.isPressed, "DOWN" => g.dpad.down.isPressed, "LEFT" => g.dpad.left.isPressed, "RIGHT" => g.dpad.right.isPressed, "UD" => g.dpad.up.isPressed || g.dpad.down.isPressed, "VIEW" => g.selectButton.isPressed, "MENU" => g.startButton.isPressed, _ => false };
        }
        /// The key for something, dressed up to stand in front of what it does.
        public static string Tag(Act a) => touch ? "" : padUsed ? Key(a) + "  " : $"<color=#ffc933>[{Key(a)}]</color>  ";
        /// The same thing for people to say out loud, without any paint on it.
        public static string Say(Act a) => padUsed && !touch ? a switch { Act.Phone => "" + Icon("VIEW"), Act.Use => "" + Icon("A"), _ => "" + Icon("Y") } : Key(a);
        static bool hadPad, padLive; static int strays; public static bool told;
        /// Which controls is this person holding? The buttons on the glass are only for somebody with nothing else: a controller that is plugged in
        /// puts them away for good, and so does typing. Some phones claim to have a controller when they do not, so if nothing ever comes out of it and
        /// somebody keeps poking at the road, they get their buttons after all.
        static void Who(Keyboard k, Gamepad g)
        {
            bool lost = hadPad && g == null && padUsed; bool pad = g != null; if (pad != hadPad) { hadPad = pad; padLive = false; strays = 0; padUsed = pad && Application.isMobilePlatform; if (!pad && Application.isMobilePlatform) touched = true; }
            if (k != null && k.anyKey.wasPressedThisFrame && !k.escapeKey.wasPressedThisFrame) touched = padUsed = false;     // the back button on a phone is an Escape key
            var t = Touchscreen.current; if (t != null) foreach (var f in t.touches) if (f.press.wasPressedThisFrame)
            {
                touched = true; bool said = Talk.I && Talk.I.Speaking; if (pad) { padUsed = true; if (!padLive && !said && !uiMode && Hud.Shown && ++strays == 4) Hud.Toast("Playing with the controller. If you don't have one, keep tapping and the buttons will come back.", Ui.Yellow); }
                if (said && !uiMode && Talk.I.Under(f.position.ReadValue())) down.Add(Act.Next);
            }
            if (pad && Live(g)) { padUsed = padLive = true; strays = 0; }
            touch = touched && (!pad || strays >= 8); if (!pad) Stranger(); bool on = padUsed && !touch; if (on && !told && Hud.Shown && !uiMode) { told = true; Hud.Toast($"Controller connected.  {P("MENU")} shows every button.", Ui.Green); } if (!pad) told = false;
            if (lost && !Bot.on && Game.I.playing && !Menu.I.Open) { Menu.I.PauseMenu(); Hud.Toast("The controller fell asleep. So did the clock. Take your time.", Ui.Yellow); }
        }
        /// Something is plugged in and being pressed, but it does not speak controller.
        static bool sorry; static void Stranger()
        {
            var s = Joystick.current; if (sorry || s == null || !Hud.Shown || uiMode) return; foreach (var c in s.allControls) if (c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame) { sorry = true; Hud.Toast("The game doesn't know this controller. Xbox and PlayStation kinds work. If it has a mode switch, try the other side.", Ui.Yellow); return; }
        }
        static bool Live(Gamepad g) { if (g.leftStick.ReadValue().magnitude > .3f || g.rightStick.ReadValue().magnitude > .3f || Trigger(g, 0) > .2f || Trigger(g, 1) > .2f || g.dpad.ReadValue().sqrMagnitude > .1f) return true; return g.buttonSouth.isPressed || g.buttonNorth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed || g.leftStickButton.isPressed || g.rightStickButton.isPressed; }
        public static int Mode => touch ? 2 : padUsed ? 1 : 0;
        public static string Key(Act a) => touch ? a switch { Act.Use => "USE", Act.Enter => "DOOR", Act.Horn => "HORN", Act.Phone => "PHONE", Act.Line => "LINE", _ => "" } : padUsed ? P(a switch { Act.Use or Act.Next or Act.Yes => "A", Act.Enter => "Y", Act.Horn => "X", Act.Phone or Act.Map => "VIEW", Act.Line or Act.Beacon => "RIGHT", Act.Lights => "LS", Act.Camera => "RS", Act.Radio => "LEFT", _ => "MENU" }) : a switch { Act.Use => "E", Act.Enter => "F", Act.Horn => "H", Act.Phone => "TAB", Act.Line => "Q", Act.Lights => "L", Act.Beacon => "J", Act.Camera => "C", Act.Map => "M", _ => "" };
        static string K(string t, string p, string k) => touch ? t : padUsed ? P(p) : k;
        public static string WinchIn => K("WINCH IN", "RB", "G"); public static string Down_ => K("LIFT ▼", "DOWN", "V"); public static string Up_ => K("LIFT ▲", "UP", "R");
        public static string Walk => K("LEFT STICK", "LS", "W A S D"); public static string Steer => K("LEFT STICK", "LS", "A D"); public static string Gas => K("GAS", "RT", "W"); public static string Stop => K("BRAKE", "LT", "S"); public static string Hand => K("HOLD", "B", "SPACE"); public static string Run => K("PUSH FAR", "RT", "SHIFT"); public static string Look_ => K("DRAG", "RS", "MOUSE");
        public static string BoomKeys => touch ? "▲ ▼ ◀ ▶" : padUsed ? P("LEFT") + " then " + P("RS") : "ARROWS"; public static string ReachKeys => touch ? "REACH" : padUsed ? P("LEFT") + " then " + P("UD") : "[ ]";
    }

    /// The camera. Follows Joe on foot, his truck on the road, and faces when they are talking.
    public class CamRig : MonoBehaviour
    {
        public static CamRig I; public static Camera Cam; public Transform target; public Vehicle vehicle; public float yaw, pitch = 14; float dist = 8, shake, idle, fov = 58; Vector3 pos, piv; public int mode; public Transform shotA, shotB; public Vector3? fixedPos, fixedLook; float cut; public bool snap = true; public float zoom = 1; float backT, over, slow, push, shoulder = .42f;
        public static CamRig Make() { var g = new GameObject("Camera") { tag = "MainCamera" }; Cam = g.AddComponent<Camera>(); Cam.eventMask = 0; Cam.nearClipPlane = .12f; Cam.farClipPlane = Game.Mobile ? 1100 : 2600; Cam.allowHDR = true; Cam.allowMSAA = true; g.AddComponent<AudioListener>(); var d = g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = Game.Mobile ? UnityEngine.Rendering.Universal.AntialiasingMode.None : UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; return I = g.AddComponent<CamRig>(); }
        public static void Shake(float f) { In.Buzz(f); if (I) I.shake = Mathf.Max(I.shake, f); }
        public void Behind(float y) { yaw = y; pitch = 14; snap = true; }
        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; shake = Mathf.MoveTowards(shake, 0, dt * 1.6f); var j = new Vector3(Mathf.PerlinNoise(Time.time * 26, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 26) - .5f, 0) * shake * .7f; if (fixedPos is Vector3 fp) { transform.position = snap ? fp : U.Damp(transform.position, fp, 3, dt); var lk = fixedLook ?? fp + Vector3.forward; transform.rotation = Quaternion.LookRotation(lk + j - transform.position); Cam.fieldOfView = fov = U.Damp(fov, 50 / zoom, 5, dt); pos = transform.position; if (snap) Gfx.Cut(); snap = false; return; }
            if (shotA && shotB) { Shot(dt); return; } if (!target) return; float sens = Save.D.sens; bool moved = In.look.sqrMagnitude > .02f; if (Time.timeScale > 0) { yaw += In.look.x * sens; pitch = Mathf.Clamp(pitch - In.look.y * sens * (Save.D.invert ? -1 : 1), -24, 72); } idle = moved ? 0 : idle + dt;
            if (vehicle)
            {
                var tt = TowTruck.Cur; float len = vehicle.half.z * 2 + (tt && tt.load ? tt.load.half.z * 1.3f : 0) + (tt && tt.trailer ? 9 : 0); float sp = Mathf.Abs(vehicle.speed); bool back = vehicle.throttle < 0 && vehicle.speed < .6f; if (idle > 1.6f && sp > 1.2f) { float want = vehicle.transform.eulerAngles.y; yaw = Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-(vehicle.speed > 0 ? 2.4f : .5f) * dt)); pitch = U.Damp(pitch, back ? 24 : 12, 1.6f, dt); } float wd = (mode == 1 ? .75f : mode == 2 ? 1.45f : 1) * (4.2f + len * .72f); if (back) backT = 2.2f; else if (vehicle.speed > 1.5f) backT = 0; else backT -= dt; Vehicle near = null; var gap = Vector3.zero; if (tt && vehicle == tt.v && backT > 0 && !tt.Hauling) near = tt.Near(out _, out gap, 13); over = U.Damp(over, near && idle > .5f ? 1 : 0, 2.6f, dt); if (near && idle > .5f) { float away = Mathf.Clamp(-gap.z, 0, 12); wd = Mathf.Lerp(wd, 8.6f + away * .55f, over); pitch = U.Damp(pitch, 50, 2.6f, dt); yaw = Mathf.LerpAngle(yaw, vehicle.transform.eulerAngles.y, 1 - Mathf.Exp(-2 * dt)); } // look down at the gap between the hitch and the bumper
                dist = U.Damp(dist, wd, 3, dt); slow = snap ? vehicle.speed : U.Damp(slow, vehicle.speed, 4, dt); push = snap ? 0 : U.Damp(push, Mathf.Clamp(vehicle.speed - slow, -2.6f, 1.8f) * .45f * (1 - over), 8, dt); piv = vehicle.transform.position + Vector3.up * (1.2f + vehicle.half.y * .75f) + (over > .02f && tt ? -vehicle.transform.forward * over * (vehicle.half.z + 1.2f + Mathf.Clamp(-gap.z, 0, 12) * .45f) : tt && tt.Hauling ? -vehicle.transform.forward * 1.2f : Vector3.zero); fov = U.Damp(fov, 56 + Mathf.Min(16, sp * .42f), 3, dt); if (sp > 26) j += new Vector3(Mathf.PerlinNoise(Time.time * 9, 3) - .5f, Mathf.PerlinNoise(3, Time.time * 9) - .5f, 0) * (sp - 26) * .006f;
            }
            else { dist = U.Damp(dist, mode == 1 ? 2.3f : mode == 2 ? 6 : 3.7f, 5, dt); var r = Quaternion.Euler(0, yaw, 0) * Vector3.right; if (In.Mode != 0 && idle > 1.2f && Time.timeScale > 0 && !Player.I.locked) yaw += In.move.x * 55 * dt; var hd = target.position + Vector3.up * 1.58f; float room = Physics.SphereCast(hd, .28f, r, out var wl, .42f, Lay.CamMask | 1 << Lay.Vehicle, QueryTriggerInteraction.Ignore) ? wl.distance : .42f; shoulder = Mathf.Min(U.Damp(shoulder, .42f, 5, dt), room); piv = hd + r * shoulder; fov = U.Damp(fov, 60, 5, dt); }
            var rot = Quaternion.Euler(pitch, yaw, 0); var dir = rot * Vector3.back; float D = dist + (vehicle ? push : 0); int mask = vehicle ? Lay.CamMask : Lay.CamMask | 1 << Lay.Vehicle; if (Physics.SphereCast(piv, .28f, dir, out var h, D, mask, QueryTriggerInteraction.Ignore)) D = Mathf.Max(vehicle ? 2.5f : .7f, h.distance); var p = piv + dir * D; pos = p; transform.position = pos + rot * j; transform.rotation = rot * Quaternion.Euler(vehicle ? -4 : 0, 0, j.x * 5); Cam.fieldOfView = fov / zoom; if (snap) Gfx.Cut(); snap = false;
        }
        /// Over-the-shoulder conversation framing.
        void Shot(float dt)
        {
            Vector3 a = shotA.position, b = shotB.position; var d = (b - a).Flat().normalized; if (d == Vector3.zero) d = Vector3.forward; var side = Vector3.Cross(Vector3.up, d); cut += dt; var p = b - d * 1.35f + side * .62f + Vector3.up * .05f; if (Physics.Linecast(b, p, out var h, Lay.CamMask | 1 << Lay.Vehicle)) p = h.point + (b - p).normalized * .15f; transform.position = U.Damp(transform.position, p, (transform.position - p).magnitude > 6 ? 60 : 6, dt); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(b + Vector3.up * .02f - transform.position + side * .18f), 1 - Mathf.Exp(-8 * dt)); fov = U.Damp(fov, 40, 4, dt); Cam.fieldOfView = fov;
        }
    }
}
