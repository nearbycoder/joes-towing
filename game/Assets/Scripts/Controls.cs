using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JoesTowing
{
    public enum Act { Use, Enter, Horn, Lights, Beacon, Camera, Phone, Map, Line, Pause, Next, Radio, Yes }

    /// One place for keyboard, mouse, gamepad and touch.
    public static class In
    {
        public static Vector2 move, look; public static float lever, winch, boomEl, boomYaw, boomExt; public static bool brake, sprint, jump, uiMode; public static bool padUsed, touch; static readonly HashSet<Act> down = new(), held = new(), tHeld = new(), tDown = new(); public static bool horn => held.Contains(Act.Horn);
        // the touch overlay and the test driver write here
        public static Vector2 tMove, tLook; public static float tGas, tLever, tWinch, tBoomEl, tBoomYaw, tBoomExt; public static bool tBrake; public static bool bot; public static Vector2 bMove; public static float bLever, bWinch, bBoomEl, bBoomYaw, bBoomExt; public static bool bBrake; public static readonly HashSet<Act> bDown = new();
        public static bool Held(Act a) => held.Contains(a); public static readonly HashSet<Act> bHeld = new(); public static void Consume() => down.Clear(); static bool swallow; public static void Swallow() => swallow = true;
        public static bool Down(Act a) => down.Contains(a) && !(Eat && a is Act.Use);
        public static void TouchPress(Act a) { tDown.Add(a); } public static void TouchHold(Act a, bool on) { if (on) tHeld.Add(a); else tHeld.Remove(a); }
        public static int choice; /// set when a key press was used up by the dialogue box
        public static bool Eat;
        public static void Read()
        {
            Eat = false; down.Clear(); held.Clear(); move = look = Vector2.zero; lever = winch = boomEl = boomYaw = boomExt = 0; brake = sprint = jump = false; choice = -1;
            if (bot) { move = bMove; lever = bLever; winch = bWinch; boomEl = bBoomEl; boomYaw = bBoomYaw; boomExt = bBoomExt; brake = bBrake; foreach (var a in bDown) down.Add(a); bDown.Clear(); foreach (var a in bHeld) held.Add(a); return; }
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            if (k != null)
            {
                float A(Key n, Key p) => (k[p].isPressed ? 1 : 0) - (k[n].isPressed ? 1 : 0); void D(Key q, Act a) { if (k[q].wasPressedThisFrame) { down.Add(a); padUsed = false; } if (k[q].isPressed) held.Add(a); }
                move = new Vector2(A(UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.D), A(UnityEngine.InputSystem.Key.S, UnityEngine.InputSystem.Key.W)); boomEl = A(UnityEngine.InputSystem.Key.DownArrow, UnityEngine.InputSystem.Key.UpArrow); boomYaw = A(UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.RightArrow); boomExt = A(UnityEngine.InputSystem.Key.LeftBracket, UnityEngine.InputSystem.Key.RightBracket); lever = A(UnityEngine.InputSystem.Key.V, UnityEngine.InputSystem.Key.R); winch = A(UnityEngine.InputSystem.Key.B, UnityEngine.InputSystem.Key.G); brake = k[UnityEngine.InputSystem.Key.Space].isPressed; jump = k[UnityEngine.InputSystem.Key.Space].wasPressedThisFrame; sprint = k[UnityEngine.InputSystem.Key.LeftShift].isPressed;
                D(UnityEngine.InputSystem.Key.E, Act.Use); D(UnityEngine.InputSystem.Key.F, Act.Enter); D(UnityEngine.InputSystem.Key.H, Act.Horn); D(UnityEngine.InputSystem.Key.L, Act.Lights); D(UnityEngine.InputSystem.Key.J, Act.Beacon); D(UnityEngine.InputSystem.Key.C, Act.Camera); D(UnityEngine.InputSystem.Key.Tab, Act.Phone); D(UnityEngine.InputSystem.Key.M, Act.Map); D(UnityEngine.InputSystem.Key.Q, Act.Line); D(UnityEngine.InputSystem.Key.Escape, Act.Pause); D(UnityEngine.InputSystem.Key.Enter, Act.Next); D(UnityEngine.InputSystem.Key.Enter, Act.Yes); D(UnityEngine.InputSystem.Key.Period, Act.Radio); for (int i = 0; i < 4; i++) if (k[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) choice = i;
            }
            if (m != null && !uiMode && !touch) { look = m.delta.ReadValue() * .11f; if (m.leftButton.wasPressedThisFrame) down.Add(Act.Next); }
            if (g != null)
            {
                var l = g.leftStick.ReadValue(); if (l.magnitude > .15f || g.buttonSouth.isPressed || g.rightTrigger.ReadValue() > .1f) padUsed = true; if (padUsed)
                {
                    bool mod = g.leftShoulder.isPressed; float tr = g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue(); move += new Vector2(l.x, Game.Driving ? tr : l.y); var r = g.rightStick.ReadValue(); if (mod) { boomEl += r.y; boomYaw += r.x; } else look += r * 160 * Time.unscaledDeltaTime; var dp = g.dpad.ReadValue(); if (mod) boomExt += dp.y; else { lever += dp.y; winch += dp.x; } brake |= g.buttonEast.isPressed; sprint |= g.leftStickButton.isPressed || g.rightTrigger.ReadValue() > .5f;
                    void D(UnityEngine.InputSystem.Controls.ButtonControl b, Act a) { if (b.wasPressedThisFrame) down.Add(a); if (b.isPressed) held.Add(a); } D(g.buttonSouth, Act.Use); D(g.buttonNorth, Act.Enter); D(g.buttonWest, Act.Horn); D(g.rightShoulder, Act.Line); D(g.selectButton, Act.Phone); D(g.startButton, Act.Pause); D(g.rightStickButton, Act.Camera);
                    if (dp.y > .5f && uiMode) { }
                }
            }
            if (touch) { move += tMove; if (Game.Driving) move.y = tGas; look += tLook; tLook = Vector2.zero; lever += tLever; winch += tWinch; boomEl += tBoomEl; boomYaw += tBoomYaw; boomExt += tBoomExt; brake |= tBrake; foreach (var a in tDown) down.Add(a); foreach (var a in tHeld) held.Add(a); sprint |= tMove.magnitude > .92f; } tDown.Clear();
            move.x = Mathf.Clamp(move.x, -1, 1); move.y = Mathf.Clamp(move.y, -1, 1); lever = Mathf.Clamp(lever, -1, 1); winch = Mathf.Clamp(winch, -1, 1);
            if (swallow) { if (held.Contains(Act.Use)) held.Remove(Act.Use); else swallow = false; }
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) touch = true;
        }
        public static string Key(Act a) => touch ? a switch { Act.Use => Game.Driving ? "DO IT" : "USE", Act.Enter => "DOOR", Act.Horn => "HORN", Act.Phone => "PHONE", Act.Line => "LINE", _ => "" } : padUsed ? a switch { Act.Use => "A", Act.Enter => "Y", Act.Horn => "X", Act.Phone => "SELECT", Act.Line => "RB", _ => "" } : a switch { Act.Use => "E", Act.Enter => "F", Act.Horn => "H", Act.Phone => "TAB", Act.Line => "Q", Act.Lights => "L", Act.Beacon => "J", Act.Camera => "C", Act.Map => "M", _ => "" };
        public static string LeverKeys => touch ? "LIFT ▲▼" : padUsed ? "D-PAD UP/DOWN" : "R / V"; public static string WinchKeys => touch ? "WINCH" : padUsed ? "D-PAD LEFT/RIGHT" : "B / G"; public static string WinchIn => touch ? "WINCH IN" : padUsed ? "D-PAD RIGHT" : "G"; public static string Down_ => touch ? "LIFT ▼" : padUsed ? "D-PAD DOWN" : "V"; public static string Up_ => touch ? "LIFT ▲" : padUsed ? "D-PAD UP" : "R";
    }

    /// The camera. Follows Joe on foot, his truck on the road, and faces when they are talking.
    public class CamRig : MonoBehaviour
    {
        public static CamRig I; public static Camera Cam; public Transform target; public Vehicle vehicle; public float yaw, pitch = 14; float dist = 8, shake, idle, fov = 58; Vector3 pos, piv; public int mode; public Transform shotA, shotB; public Vector3? fixedPos, fixedLook; float cut; public bool snap = true; public float zoom = 1; float backT, over;
        public static CamRig Make() { var g = new GameObject("Camera") { tag = "MainCamera" }; Cam = g.AddComponent<Camera>(); Cam.eventMask = 0; Cam.nearClipPlane = .12f; Cam.farClipPlane = Game.Mobile ? 1100 : 2600; Cam.allowHDR = true; Cam.allowMSAA = true; g.AddComponent<AudioListener>(); var d = g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = Game.Mobile ? UnityEngine.Rendering.Universal.AntialiasingMode.None : UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; return I = g.AddComponent<CamRig>(); }
        public static void Shake(float f) { if (I) I.shake = Mathf.Max(I.shake, f); }
        public void Behind(float y) { yaw = y; pitch = 14; snap = true; }
        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; shake = Mathf.MoveTowards(shake, 0, dt * 1.6f); var j = new Vector3(Mathf.PerlinNoise(Time.time * 26, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 26) - .5f, 0) * shake * .7f; if (fixedPos is Vector3 fp) { transform.position = snap ? fp : U.Damp(transform.position, fp, 3, dt); var lk = fixedLook ?? fp + Vector3.forward; transform.rotation = Quaternion.LookRotation(lk + j - transform.position); Cam.fieldOfView = fov = U.Damp(fov, 50 / zoom, 5, dt); pos = transform.position; snap = false; return; }
            if (shotA && shotB) { Shot(dt); return; } if (!target) return; float sens = Save.D.sens; bool moved = In.look.sqrMagnitude > .02f; if (Time.timeScale > 0) { yaw += In.look.x * sens; pitch = Mathf.Clamp(pitch - In.look.y * sens * (Save.D.invert ? -1 : 1), -24, 72); } idle = moved ? 0 : idle + dt;
            if (vehicle)
            {
                var tt = TowTruck.Cur; float len = vehicle.half.z * 2 + (tt && tt.load ? tt.load.half.z * 1.3f : 0) + (tt && tt.trailer ? 9 : 0); float sp = Mathf.Abs(vehicle.speed); bool back = vehicle.throttle < 0 && vehicle.speed < .6f; if (idle > 1.6f && sp > 1.2f) { float want = vehicle.transform.eulerAngles.y; yaw = Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-(vehicle.speed > 0 ? 2.4f : .5f) * dt)); pitch = U.Damp(pitch, back ? 24 : 12, 1.6f, dt); } float wd = (mode == 1 ? .75f : mode == 2 ? 1.45f : 1) * (4.2f + len * .72f); if (back) backT = 2.2f; else if (vehicle.speed > 1.5f) backT = 0; else backT -= dt; Vehicle near = null; var gap = Vector3.zero; if (tt && vehicle == tt.v && backT > 0 && !tt.Hauling) near = tt.Near(out _, out gap, 13); over = U.Damp(over, near && idle > .5f ? 1 : 0, 2.6f, dt); if (near && idle > .5f) { float away = Mathf.Clamp(-gap.z, 0, 12); wd = Mathf.Lerp(wd, 8.6f + away * .55f, over); pitch = U.Damp(pitch, 50, 2.6f, dt); yaw = Mathf.LerpAngle(yaw, vehicle.transform.eulerAngles.y, 1 - Mathf.Exp(-2 * dt)); } // look down at the gap between the hitch and the bumper
                dist = U.Damp(dist, wd, 3, dt); piv = vehicle.transform.position + Vector3.up * (1.2f + vehicle.half.y * .75f) + (over > .02f && tt ? -vehicle.transform.forward * over * (vehicle.half.z + 1.2f + Mathf.Clamp(-gap.z, 0, 12) * .45f) : tt && tt.Hauling ? -vehicle.transform.forward * 1.2f : Vector3.zero); fov = U.Damp(fov, 56 + Mathf.Min(16, sp * .42f), 3, dt); if (sp > 26) j += new Vector3(Mathf.PerlinNoise(Time.time * 9, 3) - .5f, Mathf.PerlinNoise(3, Time.time * 9) - .5f, 0) * (sp - 26) * .006f;
            }
            else { dist = U.Damp(dist, mode == 1 ? 2.3f : mode == 2 ? 6 : 3.7f, 5, dt); var r = Quaternion.Euler(0, yaw, 0) * Vector3.right; piv = target.position + Vector3.up * 1.58f + r * .42f; fov = U.Damp(fov, 60, 5, dt); }
            var rot = Quaternion.Euler(pitch, yaw, 0); var dir = rot * Vector3.back; float D = dist; int mask = vehicle ? Lay.CamMask : Lay.CamMask | 1 << Lay.Vehicle; if (Physics.SphereCast(piv, .28f, dir, out var h, D, mask, QueryTriggerInteraction.Ignore)) D = Mathf.Max(vehicle ? 2.5f : .7f, h.distance); var p = piv + dir * D; pos = p; transform.position = pos + rot * j; transform.rotation = rot * Quaternion.Euler(vehicle ? -4 : 0, 0, j.x * 5); Cam.fieldOfView = fov / zoom; snap = false;
        }
        /// Over-the-shoulder conversation framing.
        void Shot(float dt)
        {
            Vector3 a = shotA.position, b = shotB.position; var d = (b - a).Flat().normalized; if (d == Vector3.zero) d = Vector3.forward; var side = Vector3.Cross(Vector3.up, d); cut += dt; var p = b - d * 1.35f + side * .62f + Vector3.up * .05f; if (Physics.Linecast(b, p, out var h, Lay.CamMask | 1 << Lay.Vehicle)) p = h.point + (b - p).normalized * .15f; transform.position = U.Damp(transform.position, p, (transform.position - p).magnitude > 6 ? 60 : 6, dt); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(b + Vector3.up * .02f - transform.position + side * .18f), 1 - Mathf.Exp(-8 * dt)); fov = U.Damp(fov, 40, 4, dt); Cam.fieldOfView = fov;
        }
    }
}
