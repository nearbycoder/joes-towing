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
        Setup.Stamp(); Stock(); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = Out + "/" + path, options = o });
        Debug.Log($"BUILD {t} {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0}s errors={r.summary.totalErrors}"); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
    }
    /// A list of the things worth unpacking before anybody needs them (Lib.Stock does that while the title is up).
    static void Stock()
    {
        string R = Application.dataPath + "/Resources/"; var l = new System.Collections.Generic.List<string>(); foreach (var (d, pat, max) in new[] { ("Audio", "*.wav", 500 << 10), ("Models/People", "*.fbx", 1 << 30), ("Models/Cars", "*.fbx", 1 << 30), ("Portraits", "*.png", 1 << 30), ("Models/Trucks", "*.fbx", 1 << 30) }) foreach (var f in System.IO.Directory.GetFiles(R + d, pat).OrderBy(f => f)) if (new System.IO.FileInfo(f).Length < max) l.Add(d + "/" + System.IO.Path.GetFileNameWithoutExtension(f));
        var t = string.Join("\n", l) + "\n"; if (!System.IO.File.Exists(R + "stock.txt") || System.IO.File.ReadAllText(R + "stock.txt") != t) { System.IO.File.WriteAllText(R + "stock.txt", t); AssetDatabase.ImportAsset("Assets/Resources/stock.txt"); }
    }
    static void Mono() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
    public static void Dev() { Mono(); UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64; Go(BuildTarget.StandaloneOSX, "dev/JoeDev.app"); }
    public static void Mac() { Mono(); UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64; Go(BuildTarget.StandaloneOSX, "mac/Joe's Towing.app"); }
    public static void Windows()
    {   // see Gfx.Stp
        var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Desktop.asset")); so.FindProperty("m_UpscalingFilter").intValue = 3; so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); Mono(); Go(BuildTarget.StandaloneWindows64, "windows/JoesTowing/JoesTowing.exe"); }
    public static void Linux() { Mono(); Go(BuildTarget.StandaloneLinux64, "linux/JoesTowing/JoesTowing.x86_64"); }
    public static void Android() { EditorUserBuildSettings.buildAppBundle = false; Go(BuildTarget.Android, "android/JoesTowing.apk"); }
    /// The browser build leaves the voices beside the game instead of inside it: see Voice.cs. build-all.sh keeps them out of this project copy and says where they are.
    public static void Web()
    {
        Tuned(); Go(BuildTarget.WebGL, "web"); var from = Environment.GetEnvironmentVariable("JOE_VOICES") ?? Application.dataPath + "/Resources/Voice"; var to = Out + "/web/StreamingAssets/voice"; if (System.IO.Directory.Exists(to)) System.IO.Directory.Delete(to, true); System.IO.Directory.CreateDirectory(to); foreach (var f in System.IO.Directory.GetFiles(from, "*.mp3")) System.IO.File.Copy(f, to + "/" + System.IO.Path.GetFileName(f));
        from = System.IO.Path.GetDirectoryName(from.TrimEnd('/')) + "/Song"; to = Out + "/web/StreamingAssets/song"; if (System.IO.Directory.Exists(to)) System.IO.Directory.Delete(to, true); System.IO.Directory.CreateDirectory(to); if (System.IO.Directory.Exists(from)) foreach (var f in System.IO.Directory.GetFiles(from, "*.mp3")) System.IO.File.Copy(f, to + "/" + System.IO.Path.GetFileName(f));
    }
    /// Knobs for the browser build. JOE_WEB is for experiments: "old" is how 1.1 was built, "names" keeps function names for the profiler.
    static void Tuned()
    {
        var x = Environment.GetEnvironmentVariable("JOE_WEB") ?? ""; bool quick = x.Contains("quick"); PlayerSettings.WebGL.emscriptenArgs = x.Contains("names") ? "--profiling-funcs" : "";
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = quick ? UnityEditor.WebGL.WasmCodeOptimization.BuildTimes : UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO; PlayerSettings.WebGL.wasm2023 = !x.Contains("plain"); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSpeed); PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, quick ? Il2CppCompilerConfiguration.Release : Il2CppCompilerConfiguration.Master); PlayerSettings.SetIl2CppStacktraceInformation(NamedBuildTarget.WebGL, Il2CppStacktraceInformation.MethodOnly);
    }
    public static void iOS() => Go(BuildTarget.iOS, "ios");
}
