using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Command-line builds: Unity -batchmode -quit -projectPath game -executeMethod Builder.Mac (or Windows, Linux, Android, Web, iOS, Dev)
public static class Builder
{
    static string Out => Environment.GetEnvironmentVariable("JOE_OUT") ?? System.IO.Path.GetFullPath(Application.dataPath + "/../../builds");
    static void Go(BuildTarget t, string path, BuildOptions o = BuildOptions.None)
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = Out + "/" + path, options = o });
        Debug.Log($"BUILD {t} {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0}s errors={r.summary.totalErrors}"); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
    }
    static void Mono() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
    public static void Dev() { Mono(); UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64; Go(BuildTarget.StandaloneOSX, "dev/JoeDev.app"); }
    public static void Mac() { Mono(); UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64; Go(BuildTarget.StandaloneOSX, "mac/Joe's Towing.app"); }
    public static void Windows() { Mono(); Go(BuildTarget.StandaloneWindows64, "windows/JoesTowing/JoesTowing.exe"); }
    public static void Linux() { Mono(); Go(BuildTarget.StandaloneLinux64, "linux/JoesTowing/JoesTowing.x86_64"); }
    public static void Android() { EditorUserBuildSettings.buildAppBundle = false; Go(BuildTarget.Android, "android/JoesTowing.apk"); }
    /// The browser build leaves the voices beside the game instead of inside it: see Voice.cs. build-all.sh keeps them out of this project copy and says where they are.
    public static void Web()
    {
        Go(BuildTarget.WebGL, "web"); var from = Environment.GetEnvironmentVariable("JOE_VOICES") ?? Application.dataPath + "/Resources/Voice"; var to = Out + "/web/StreamingAssets/voice"; if (System.IO.Directory.Exists(to)) System.IO.Directory.Delete(to, true); System.IO.Directory.CreateDirectory(to); foreach (var f in System.IO.Directory.GetFiles(from, "*.mp3")) System.IO.File.Copy(f, to + "/" + System.IO.Path.GetFileName(f));
    }
    public static void iOS() => Go(BuildTarget.iOS, "ios");
}
