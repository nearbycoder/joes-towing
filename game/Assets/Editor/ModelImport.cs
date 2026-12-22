using UnityEditor;
using UnityEngine;

/// Import rules so contributors can just drop files in: no materials, no rigs, readable meshes, looping audio.
class ModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None; m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.importCameras = false; m.importLights = false;
        m.isReadable = true; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.meshCompression = ModelImporterMeshCompression.Off;
        m.preserveHierarchy = true; m.useFileScale = true; m.generateSecondaryUV = false; m.weldVertices = true; m.addCollider = false; m.importBlendShapes = false; m.sortHierarchyByName = false;
    }
    /// One submesh and one material per part, so everything can be instanced.
    void OnPostprocessModel(GameObject g)
    {
        foreach (var f in g.GetComponentsInChildren<MeshFilter>())
        {
            var m = f.sharedMesh; if (m.subMeshCount > 1) { var t = m.triangles; if (m.vertexCount > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.subMeshCount = 1; m.SetTriangles(t, 0); m.RecalculateBounds(); }
            var r = f.GetComponent<MeshRenderer>(); if (r) r.sharedMaterials = new Material[1];
        }
        // parts arrive flat, named "part@parent"
        var all = new System.Collections.Generic.Dictionary<string, Transform>(); var par = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var t in g.GetComponentsInChildren<Transform>()) { if (t == g.transform) continue; var n = t.name.Split('@'); all[n[0]] = t; if (n.Length > 1) par[n[0]] = n[1]; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; }
        foreach (var kv in all) if (par.TryGetValue(kv.Key, out var pn)) kv.Value.SetParent(all[pn], true);
        foreach (var kv in all) kv.Value.name = kv.Key;
    }
    public override uint GetVersion() => 5;
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("Detail.png"))
        {
            t.textureShape = TextureImporterShape.Texture2DArray; t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 6; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.maxTextureSize = 2048; t.streamingMipmaps = false; t.textureCompression = TextureImporterCompression.Uncompressed; t.filterMode = FilterMode.Trilinear;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.flipbookColumns = 4; s.flipbookRows = 4; s.textureShape = TextureImporterShape.Texture2DArray; t.SetTextureSettings(s);
        }
        else if (assetPath.Contains("/Portraits/") || assetPath.Contains("/Art/")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.alphaIsTransparency = true; }
    }
    void OnPreprocessAudio()
    {
        var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("music_");
        s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .55f : .6f; s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (assetPath.Contains("/Voice/")) { s.quality = .42f; s.loadType = AudioClipLoadType.CompressedInMemory; a.loadInBackground = true; } a.defaultSampleSettings = s; a.forceToMono = !music;
    }
}
