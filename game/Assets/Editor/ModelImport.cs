using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Import rules so contributors can just drop files in: no materials, no rigs, readable meshes, looping audio.
class ModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/")) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None; m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.importCameras = false; m.importLights = false;
        m.isReadable = assetPath.Contains("/Cars/") || assetPath.Contains("/Trucks/") || assetPath.EndsWith("/driller.fbx");   // only things that can get dented; the rest lives on the graphics chip alone
         m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.meshCompression = ModelImporterMeshCompression.Off;
        m.preserveHierarchy = true; m.useFileScale = true; m.generateSecondaryUV = false; m.weldVertices = true; m.addCollider = false; m.importBlendShapes = false; m.sortHierarchyByName = false;
    }
    /// One submesh and one material per part, so everything can be instanced.
    void OnPostprocessModel(GameObject g)
    {
        if (!assetPath.StartsWith("Assets/")) return;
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
        // simpler versions for far away, made here once instead of on everybody's computer
        var fs = g.AddComponent<JoesTowing.Fars>(); var sets = new System.Collections.Generic.List<JoesTowing.Fars.Set>(); int id = 0; Mesh Keep(Mesh x, Mesh not) { if (!x || x == not) return null; context.AddObjectToAsset("far" + id++, x); return x; }
        foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { var m = f.sharedMesh; if (!m) continue; var a = JoesTowing.Lib.Far(m); var b = JoesTowing.Lib.Far(m, true); bool card = false, soft = false; foreach (var u in m.uv2) { card |= u.y is > 14.5f and < 15.5f; soft |= u.x is > 10.5f and < 11.5f; } sets.Add(new JoesTowing.Fars.Set { card = card, soft = soft, near = m, far = Keep(a, m), mini = b == a ? null : Keep(b, m) }); }
        if (assetPath.Contains("/Cars/") || assetPath.Contains("/People/")) { fs.flatFar = Keep(JoesTowing.Lib.Flatten(g, m => JoesTowing.Lib.Far(m)), null); fs.flatMini = Keep(JoesTowing.Lib.Flatten(g, m => JoesTowing.Lib.Far(m, true)), null); }
        fs.sets = sets.ToArray(); foreach (var s in sets) { Pack(s.near); Pack(s.far); Pack(s.mini); } Pack(fs.flatFar); Pack(fs.flatMini); foreach (var s in sets) { Done(s.far); Done(s.mini); } Done(fs.flatFar); Done(fs.flatMini); JoesTowing.Lib.ForgetFars();
    }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Vx { public Vector3 p; public short nx, ny, nz, nw; public Color32 c; public ushort ax, ay, bx, by; }
    static void Done(Mesh m) { if (m) m.UploadMeshData(true); }
    /// 32 bytes a corner instead of 44: a smaller download and less for the graphics chip to read.
    static void Pack(Mesh m)
    {
        if (!m) return; var p = m.vertices; var n = m.normals; var c = m.colors32; var a = m.uv; var b = m.uv2; if (p.Length == 0 || n.Length != p.Length || c.Length != p.Length || a.Length != p.Length || b.Length != p.Length) { Debug.LogWarning("Not packed: " + m.name); return; }
        short S(float f) => (short)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 32767); ushort H(float f) => Mathf.FloatToHalf(f); var v = new Vx[p.Length]; for (int i = 0; i < v.Length; i++) v[i] = new Vx { p = p[i], nx = S(n[i].x), ny = S(n[i].y), nz = S(n[i].z), c = c[i], ax = H(a[i].x), ay = H(a[i].y), bx = H(b[i].x), by = H(b[i].y) };
        var bd = m.bounds; m.SetVertexBufferParams(v.Length, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2));
        m.SetVertexBufferData(v, 0, 0, v.Length); m.bounds = bd;
    }
    public override uint GetVersion() => 16;
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter;
        void On(int px, TextureImporterFormat desk, TextureImporterFormat web, TextureImporterFormat phone)
        {
            foreach (var (n, f, s) in new[] { ("Standalone", desk, px), ("WebGL", web, px / 2), ("Android", phone, px / 2), ("iPhone", phone, px / 2) }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = n, overridden = true, maxTextureSize = s, format = f, compressionQuality = 50 });
        }
        if (assetPath.Contains("/Resources/Pbr/"))
        {
            t.textureShape = TextureImporterShape.Texture2DArray; t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 6; t.alphaSource = TextureImporterAlphaSource.None; t.maxTextureSize = 4096; t.streamingMipmaps = false; t.filterMode = FilterMode.Trilinear; On(4096, TextureImporterFormat.BC7, TextureImporterFormat.DXT1, TextureImporterFormat.ASTC_5x5);   /* in a browser every byte is waited for */
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.flipbookColumns = 4; s.flipbookRows = 4; s.textureShape = TextureImporterShape.Texture2DArray; t.SetTextureSettings(s);
        }
        else if (assetPath.EndsWith("Lite.png"))
        {
            t.textureShape = TextureImporterShape.Texture2DArray; t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 2; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.maxTextureSize = 2048; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.Uncompressed; t.filterMode = FilterMode.Trilinear;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.flipbookColumns = 4; s.flipbookRows = 5; s.textureShape = TextureImporterShape.Texture2DArray; t.SetTextureSettings(s); t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.BC7, compressionQuality = 100 });
        }
        else if (assetPath.EndsWith("Sky.hdr")) { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.mipmapEnabled = false; t.isReadable = false; t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; t.filterMode = FilterMode.Bilinear; t.maxTextureSize = 2048; On(2048, TextureImporterFormat.BC6H, TextureImporterFormat.BC6H, TextureImporterFormat.RGB9E5); }
        else if (assetPath.EndsWith("Noise.png")) { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.mipmapEnabled = true; t.isReadable = false; t.wrapMode = TextureWrapMode.Repeat; t.textureCompression = TextureImporterCompression.Uncompressed; t.filterMode = FilterMode.Trilinear; t.alphaSource = TextureImporterAlphaSource.None; }
        else if (assetPath.EndsWith("Leaves.png") || assetPath.EndsWith("Clouds.png")) { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.mipmapEnabled = true; t.isReadable = false; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 1; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.Uncompressed; t.filterMode = FilterMode.Trilinear; t.alphaSource = TextureImporterAlphaSource.None; }
        else if (assetPath.Contains("/Resources/Load/")) { t.textureType = TextureImporterType.Default; t.mipmapEnabled = false; t.isReadable = false; t.alphaIsTransparency = assetPath.EndsWith("_fg.png"); t.alphaSource = assetPath.EndsWith("_fg.png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ; }
        else if (assetPath.Contains("/Portraits/") || assetPath.Contains("/Art/")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.alphaIsTransparency = true; }
    }
    /// Leaves get smaller with distance but there must not be fewer of them: every mip keeps the same amount of green.
    void OnPostprocessTexture(Texture2D t)
    {
        if (!assetPath.EndsWith("Leaves.png")) return; float Cover(Color[] c, float add) { int n = 0; foreach (var x in c) if (x.r + add > .5f) n++; return n / (float)c.Length; } float want = Cover(t.GetPixels(0), 0);
        for (int m = 1; m < t.mipmapCount; m++) { var c = t.GetPixels(m); float a = -.5f, b = .5f; for (int i = 0; i < 12; i++) { float q = (a + b) / 2; if (Cover(c, q) < want * (1 + m * .05f)) a = q; else b = q; } for (int i = 0; i < c.Length; i++) c[i].r = Mathf.Clamp01(c[i].r + b); t.SetPixels(c, m); } t.Apply(false);
    }
    void OnPreprocessAudio()
    {
        var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("music_");
        s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .55f : .6f; s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (assetPath.Contains("/Voice/")) { s.quality = .42f; s.loadType = AudioClipLoadType.CompressedInMemory; a.loadInBackground = true; } if (assetPath.Contains("/Song/")) { music = true; s.quality = .5f; s.loadType = AudioClipLoadType.CompressedInMemory; a.loadInBackground = true; } a.defaultSampleSettings = s; a.forceToMono = !music;
    }
}
