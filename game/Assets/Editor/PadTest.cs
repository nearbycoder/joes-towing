using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.Android; using UnityEngine.InputSystem.Android.LowLevel; using UnityEngine.InputSystem.LowLevel; using JoesTowing;
/// ./unity.sh PadTest.Run   Does the gas work on all three kinds of Android controller?
public static class PadTest
{
    public static void Run()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var g = InputSystem.AddDevice<AndroidGamepadWithDpadAxes>(); var x = InputSystem.AddDevice<XboxOneGamepadAndroid>();
        void T(string n, Gamepad d, AndroidGameControllerState s, float r, float l) { InputState.Change(d, s); float a = In.Trigger(d, 1), b = In.Trigger(d, 0); Debug.Log($"PADTEST {(Mathf.Abs(a - r) < .02f && Mathf.Abs(b - l) < .02f ? "PASS" : "FAIL")} {n}: gas {a:0.00} brake {b:0.00}"); }
        foreach (var d in new Gamepad[] { g, x }) { T(d.name + " nothing", d, new AndroidGameControllerState(), 0, 0); T(d.name + " GAS axis", d, new AndroidGameControllerState().WithAxis(AndroidAxis.Gas, .6f), .6f, 0); T(d.name + " BRAKE axis", d, new AndroidGameControllerState().WithAxis(AndroidAxis.Brake, 1), 0, 1); T(d.name + " RTRIGGER axis", d, new AndroidGameControllerState().WithAxis(AndroidAxis.Rtrigger, .7f), .7f, 0); T(d.name + " LTRIGGER axis", d, new AndroidGameControllerState().WithAxis(AndroidAxis.Ltrigger, .5f), 0, .5f); T(d.name + " R2 button", d, new AndroidGameControllerState().WithButton(AndroidKeyCode.ButtonR2), 1, 0); T(d.name + " L2 button", d, new AndroidGameControllerState().WithButton(AndroidKeyCode.ButtonL2), 0, 1); T(d.name + " A only", d, new AndroidGameControllerState().WithButton(AndroidKeyCode.ButtonA), 0, 0); }
    }
}
