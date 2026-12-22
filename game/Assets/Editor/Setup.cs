using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using JoesTowing;

/// One-shot project setup: render pipeline, materials, layers, scene, player settings. Safe to run again.
/// Menu: Joe's Towing > Set up project. Command line: -executeMethod Setup.Run
public static class Setup
{
    [MenuItem("Joe's Towing/Set up project")]
    public static void Run()
    {
        foreach (var d in new[] { "Assets/Settings", "Assets/Resources/Mats", "Assets/Scenes" }) Directory.CreateDirectory(d); AssetDatabase.Refresh();
        Layers(); var desk = Pipeline("Desktop", true); var phone = Pipeline("Phone", false); Quality(desk, phone); Materials(); Refs(); Scene(); Player(); AssetDatabase.SaveAssets(); Debug.Log("SETUP OK");
    }
    static T Asset<T>(string path, System.Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
    static void Set(SerializedObject o, string n, object v) { var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("no property " + n); return; } switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Vector3 q: p.vector3Value = q; break; case Object x: p.objectReferenceValue = x; break; } }
    static UniversalRenderPipelineAsset Pipeline(string name, bool hi)
    {
        var rd = Asset($"Assets/Settings/{name}Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); rd.renderingMode = hi ? RenderingMode.ForwardPlus : RenderingMode.Forward;
        if (hi && rd.rendererFeatures.Count == 0) { var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); ao.name = "SSAO"; AssetDatabase.AddObjectToAsset(ao, rd); var so0 = new SerializedObject(rd); var l = so0.FindProperty("m_RendererFeatures"); l.arraySize = 1; l.GetArrayElementAtIndex(0).objectReferenceValue = ao; so0.ApplyModifiedPropertiesWithoutUndo(); } if (hi) { var s = new SerializedObject(rd.rendererFeatures.First(f => f is ScreenSpaceAmbientOcclusion)); Set(s, "m_Settings.Intensity", 1.3f); Set(s, "m_Settings.Radius", .55f); Set(s, "m_Settings.DirectLightingStrength", .35f); Set(s, "m_Settings.Falloff", 130f); Set(s, "m_Settings.Downsample", true); s.ApplyModifiedPropertiesWithoutUndo(); }
        if (hi && !rd.rendererFeatures.Any(f => f is TowScreen)) { var ts = ScriptableObject.CreateInstance<TowScreen>(); ts.name = "TowScreen"; AssetDatabase.AddObjectToAsset(ts, rd); var so1 = new SerializedObject(rd); var l = so1.FindProperty("m_RendererFeatures"); l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = ts; so1.ApplyModifiedPropertiesWithoutUndo(); }
        { var ro = new SerializedObject(rd); Set(ro, "m_IntermediateTextureMode", 0); ro.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(rd); var a = Asset($"Assets/Settings/{name}.asset", () => UniversalRenderPipelineAsset.Create(rd)); var so = new SerializedObject(a);
        Set(so, "m_SupportsHDR", true); Set(so, "m_MSAA", 4); Set(so, "m_RenderScale", hi ? 1f : .9f); Set(so, "m_MainLightShadowsSupported", true); Set(so, "m_MainLightShadowmapResolution", hi ? 4096 : 1024); Set(so, "m_ShadowDistance", hi ? 170f : 60f); Set(so, "m_ShadowCascadeCount", hi ? 4 : 1); Set(so, "m_Cascade4Split", new Vector3(.07f, .2f, .48f)); Set(so, "m_ShadowDepthBias", 1.2f); Set(so, "m_ShadowNormalBias", .8f); Set(so, "m_SoftShadowsSupported", true); if (hi) Set(so, "m_UpscalingFilter", 4); /* STP: its shaders only get into the game when somebody asks for it here */ Set(so, "m_AdditionalLightsPerObjectLimit", hi ? 8 : 2); Set(so, "m_AdditionalLightShadowsSupported", false); Set(so, "m_UseSRPBatcher", true); Set(so, "m_RequireDepthTexture", false); Set(so, "m_ReflectionProbeBlending", false); Set(so, "m_ReflectionProbeBoxProjection", false);
        Set(so, "m_AdditionalLightsRenderingMode", 1); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
    }
    static void Quality(RenderPipelineAsset desk, RenderPipelineAsset phone)
    {
        GraphicsSettings.defaultRenderPipeline = desk; var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = q.FindProperty("m_QualitySettings"); l.arraySize = 2;
        for (int i = 0; i < 2; i++) { var e = l.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = i == 0 ? "Desktop" : "Phone"; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = i == 0 ? desk : phone; e.FindPropertyRelative("vSyncCount").intValue = i == 0 ? 1 : 0; e.FindPropertyRelative("anisotropicTextures").intValue = 1; e.FindPropertyRelative("excludedTargetPlatforms").ClearArray(); }
        q.FindProperty("m_CurrentQuality").intValue = 0; var per = q.FindProperty("m_PerPlatformDefaultQuality"); per.ClearArray(); int k = 0; foreach (var (n, v) in new[] { ("Android", 1), ("iPhone", 1), ("Standalone", 0), ("WebGL", 1) }) { per.InsertArrayElementAtIndex(k); var e = per.GetArrayElementAtIndex(k++); e.FindPropertyRelative("first").stringValue = n; e.FindPropertyRelative("second").intValue = v; } q.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Layers()
    {
        var t = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = t.FindProperty("layers"); string[] n = { "World", "Vehicle", "Deck", "Prop", "Person", "Fx" }; for (int i = 0; i < n.Length; i++) l.GetArrayElementAtIndex(8 + i).stringValue = n[i]; t.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < 32; i++) { Physics.IgnoreLayerCollision(13, i, true); Physics.IgnoreLayerCollision(12, i, !(i == 8 || i == 10 || i == 9)); } Physics.IgnoreLayerCollision(11, 11, true); Physics.IgnoreLayerCollision(10, 8, true); Physics.IgnoreLayerCollision(10, 10, true);
        var ph = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]); Set(ph, "m_DefaultSolverIterations", 10); Set(ph, "m_DefaultMaxAngularSpeed", 12f); ph.ApplyModifiedPropertiesWithoutUndo();
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]); Set(tm, "Fixed Timestep", .0166667f); Set(tm, "Maximum Allowed Timestep", .1f); tm.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Materials()
    {
        Material M(string n, string sh) { var s = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Shaders/{sh}.shader"); var m = Asset($"Assets/Resources/Mats/{n}.mat", () => new Material(s)); m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        M("World", "TowWorld").SetFloat("_InstTint", 0); M("House", "TowWorld").SetFloat("_InstTint", 1); var lf = M("Leaf", "TowWorld"); lf.EnableKeyword("_TOW_LEAF"); lf.renderQueue = 2450; M("Ground", "TowWorld").renderQueue = 2400; var g = M("Glass", "TowWorld"); g.EnableKeyword("_GLASS"); g.SetFloat("_Alpha", .30f); g.SetFloat("_Src", (float)BlendMode.SrcAlpha); g.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); g.SetFloat("_ZW", 0); g.renderQueue = 3000; g.SetOverrideTag("RenderType", "Transparent"); g.SetShaderPassEnabled("DepthOnly", false); g.SetShaderPassEnabled("DepthNormals", false); g.SetShaderPassEnabled("ShadowCaster", false);
        var f = M("Fx", "TowFx"); f.renderQueue = 3100; var a = M("FxAdd", "TowFx"); a.SetFloat("_Dst", 1); a.renderQueue = 3110; var d = M("Flat", "TowFx"); d.SetFloat("_Soft", 0); d.renderQueue = 3050; M("Sky", "TowSky"); M("Text", "TowText"); M("Water", "TowWater");
    }
    static void Refs()
    {
        var r = Asset("Assets/Resources/GameRefs.asset", () => ScriptableObject.CreateInstance<GameRefs>()); r.fat = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/LilitaOne-Regular.ttf"); r.slim = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BarlowCondensed-SemiBold.ttf"); r.bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BarlowCondensed-Bold.ttf"); r.noise = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Noise.png"); r.sky = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sky.hdr"); r.lite = AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/Art/Lite.png"); r.leaf = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Leaves.png"); r.cloud = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Clouds.png"); if (!r.lite || !r.leaf || !r.cloud) Debug.LogError("run blender/make_lite.py"); if (!r.noise || !r.sky || !AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/Resources/Pbr/Color.jpg") || !AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/Resources/Pbr/Surface.jpg")) Debug.LogError("Missing skies or materials: run blender/make_pbr.py");
        r.shaders = new[] { "TowWorld", "TowSky", "TowFx", "TowText", "TowWater", "TowEnv", "TowScreen" }.Select(s => AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Shaders/{s}.shader")).ToArray(); if (!r.fat || !r.slim || !r.bold) Debug.LogError("font missing"); EditorUtility.SetDirty(r);
    }
    static void Scene()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Game>(); EditorSceneManager.SaveScene(s, "Assets/Scenes/Tulsa.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Tulsa.unity", true) };
    }
    /// The version. Every build calls this, so changing the numbers here is enough.
    public static void Stamp() { PlayerSettings.bundleVersion = "1.6.0"; PlayerSettings.Android.bundleVersionCode = 8; PlayerSettings.iOS.buildNumber = "8"; }
    static void Player()
    {
        PlayerSettings.companyName = "Joes Towing"; PlayerSettings.productName = "Joe's Towing"; Stamp(); PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.statusBarHidden = true;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(t, "com.joestowing.game"); PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.appleEnableAutomaticSigning = false; PlayerSettings.iOS.requiresFullScreen = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true; PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.template = "PROJECT:Joe"; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = 256;
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); Set(ps, "activeInputHandler", 1); ps.ApplyModifiedPropertiesWithoutUndo(); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
        PlayerSettings.gcIncremental = true;
        // icons: one square picture everywhere, a padded one for round Android launchers
        foreach (var n in new[] { "Icon", "IconRound" }) { var ti = (TextureImporter)AssetImporter.GetAtPath($"Assets/Art/{n}.png"); if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport(); } }
        var ic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icon.png"); var ir = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/IconRound.png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ic }, IconKind.Any);
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.iOS }) PlayerSettings.SetIcons(t, Enumerable.Repeat(ic, PlayerSettings.GetIconSizes(t, IconKind.Application).Length).ToArray(), IconKind.Application);
        foreach (var k in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)) { var l = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, k); foreach (var i in l) if (i.maxLayerCount > 1) i.SetTextures(ir, ir); else i.SetTexture(ic); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, k, l); }
    }
}
