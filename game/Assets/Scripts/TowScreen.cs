using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace JoesTowing
{
    /// Runs TowScreen.shader at the right moments: reflections and contact shadows before anything is lit, beams of light after everything is.
    public class TowScreen : ScriptableRendererFeature
    {
        public static float beams = 1; public static Vector4 beam; public static bool reflect = true, touch = true;
        class Hist { public RTHandle prev; public Matrix4x4 vp; public bool good; public int frame; }
        Material m; Pass before, after; readonly System.Collections.Generic.Dictionary<Camera, Hist> hist = new();
        public override void Create() { before = new Pass(this, true) { renderPassEvent = RenderPassEvent.AfterRenderingPrePasses + 1 }; after = new Pass(this, false) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; }
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData data)
        {
            if (data.cameraData.cameraType != CameraType.Game) return; if (!m) { var s = Shader.Find("Hidden/Joe/TowScreen"); if (!s) return; m = CoreUtils.CreateEngineMaterial(s); } var c = data.cameraData.camera; if (!hist.TryGetValue(c, out var h)) hist[c] = h = new Hist(); before.h = after.h = h; before.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal); after.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(before); r.EnqueuePass(after);
        }
        protected override void Dispose(bool all) { foreach (var h in hist.Values) h.prev?.Release(); hist.Clear(); CoreUtils.Destroy(m); m = null; }

        class Pass : ScriptableRenderPass
        {
            readonly TowScreen o; readonly bool first; public Hist h; public Pass(TowScreen o, bool first) { this.o = o; this.first = first; profilingSampler = new ProfilingSampler(first ? "Tow reflections" : "Tow beams"); }
            class D { public TextureHandle src; public Material m; public int pass; public RTHandle rt; } static readonly Vector4 whole = new(1, 1, 0, 0); static readonly MaterialPropertyBlock bare = new(); static readonly int iWhole = Shader.PropertyToID("_BlitScaleBias");
            static int Id(string n) => Shader.PropertyToID(n); static readonly int iSsr = Id("_TowSsr"), iTouch = Id("_TowTouch"), iPrev = Id("_TowPrev"), iVP = Id("_TowVP"), iIVP = Id("_TowIVP"), iPVP = Id("_TowPrevVP"), iEye = Id("_TowEye"), iSun = Id("_TowSun"), iScr = Id("_TowScr"), iBeam = Id("_TowBeam");
            void Draw(RenderGraph g, string n, TextureHandle dst, int pass, TextureHandle src, UniversalResourceData r, int global, bool shadows, bool add = false)
            {
                using var b = g.AddRasterRenderPass<D>(n, out var d, profilingSampler); d.src = src; d.m = o.m; d.pass = pass; if (src.IsValid()) b.UseTexture(src); if (r.cameraDepthTexture.IsValid()) b.UseTexture(r.cameraDepthTexture); if (first && r.cameraNormalsTexture.IsValid()) b.UseTexture(r.cameraNormalsTexture); if (shadows && r.mainShadowsTexture.IsValid()) b.UseTexture(r.mainShadowsTexture);
                b.SetRenderAttachment(dst, 0, add ? AccessFlags.ReadWrite : AccessFlags.WriteAll); if (global != 0) b.SetGlobalTextureAfterPass(dst, global); b.AllowPassCulling(false); b.SetRenderFunc(static (D d, RasterGraphContext c) => { if (d.src.IsValid()) Blitter.BlitTexture(c.cmd, d.src, whole, d.m, d.pass); else { bare.SetVector(iWhole, whole); c.cmd.DrawProcedural(Matrix4x4.identity, d.m, d.pass, MeshTopology.Triangles, 3, 1, bare); } });
            }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var cam = f.Get<UniversalCameraData>(); var r = f.Get<UniversalResourceData>(); var ds = cam.cameraTargetDescriptor; int w = ds.width, ht = ds.height;
                TextureHandle T(string n, int x, int y, GraphicsFormat fm) => g.CreateTexture(new TextureDesc(x, y) { name = n, colorFormat = fm, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, clearBuffer = false, msaaSamples = MSAASamples.None });
                if (first)
                {
                    var p = GL.GetGPUProjectionMatrix(cam.GetProjectionMatrix(), true) * cam.GetViewMatrix(); var e = cam.worldSpaceCameraPos; var sun = RenderSettings.sun ? -RenderSettings.sun.transform.forward : Vector3.up; bool good = h.good && Time.frameCount - h.frame <= 2 && h.prev != null; o.m.SetMatrix(iVP, p); o.m.SetMatrix(iIVP, p.inverse); o.m.SetMatrix(iPVP, h.vp); o.m.SetVector(iEye, e); o.m.SetVector(iSun, sun); o.m.SetVector(iScr, new Vector4(Time.frameCount & 63, w, ht, good && reflect ? 1 : 0)); o.m.SetTexture(iPrev, good ? h.prev : Texture2D.blackTexture); h.vp = GL.GetGPUProjectionMatrix(cam.camera.nonJitteredProjectionMatrix, true) * cam.GetViewMatrix();
                    if (reflect) Draw(g, "Tow reflections", T("_TowSsr", (w + 1) / 2, (ht + 1) / 2, GraphicsFormat.R16G16B16A16_SFloat), 0, default, r, iSsr, false); if (touch) Draw(g, "Tow contact", T("_TowTouch", w, ht, GraphicsFormat.R8_UNorm), 1, default, r, iTouch, false); if (!reflect) Shader.SetGlobalTexture(iSsr, Texture2D.blackTexture); if (!touch) Shader.SetGlobalTexture(iTouch, Texture2D.whiteTexture); return;
                }
                if (r.isActiveTargetBackBuffer || !r.activeColorTexture.IsValid()) { h.good = false; return; }
                var dd = new RenderTextureDescriptor((w + 1) / 2, (ht + 1) / 2, GraphicsFormat.B10G11R11_UFloatPack32, 0) { useMipMap = true, autoGenerateMips = false }; if (RenderingUtils.ReAllocateHandleIfNeeded(ref h.prev, dd, FilterMode.Trilinear, TextureWrapMode.Clamp, name: "_TowPrev")) h.good = false;
                var prev = g.ImportTexture(h.prev); Draw(g, "Tow remember", prev, 2, r.activeColorTexture, r, 0, false); using (var b = g.AddUnsafePass<D>("Tow remember, blurred", out var d, profilingSampler)) { d.rt = h.prev; b.UseTexture(prev, AccessFlags.ReadWrite); b.AllowPassCulling(false); b.SetRenderFunc(static (D d, UnsafeGraphContext c) => CommandBufferHelpers.GetNativeCommandBuffer(c.cmd).GenerateMips(d.rt)); } h.good = true; h.frame = Time.frameCount;
                if (beam.w <= 0 || beam.x + beam.y + beam.z < .002f || beams <= 0) return; o.m.SetVector(iBeam, new Vector4(beam.x * beams, beam.y * beams, beam.z * beams, beam.w)); var q = T("_TowBeams", (w + 1) / 2, (ht + 1) / 2, GraphicsFormat.B10G11R11_UFloatPack32); Draw(g, "Tow beams", q, 3, default, r, 0, true); Draw(g, "Tow beams on top", r.activeColorTexture, 4, q, r, 0, false, true);
            }
        }
    }
}
