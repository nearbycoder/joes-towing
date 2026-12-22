using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// Light from real skies. Eight photographed ones (Poly Haven, CC0) are mixed for the hour and the weather, turned so their sun is where ours is and tinted to the
    /// colours of the day. What comes out is the sky you see, a small box of it that shiny things look into, and nine numbers for the light that comes from all around.
    public static class Env
    {
        const int Dawn = 0, Morning = 1, Noon = 2, Late = 3, Sunset = 4, Dusk = 5, Night = 6, Gray = 7;
        static readonly (float h, int k)[] K = { (0, Night), (5.2f, Night), (6.3f, Dawn), (7.6f, Morning), (9.6f, Noon), (15.6f, Noon), (17.2f, Late), (18.6f, Sunset), (19.7f, Dusk), (20.8f, Night), (24, Night) };
        static float[] d; const int Row = 61; static Material m; static CommandBuffer cb; static RenderTexture raw, env; static int step, size; static float rest; static bool hurry = true; static Vector4 last; static float drift;
        static readonly Vector4[] map = new Vector4[3], lo = new Vector4[3], hi = new Vector4[3], sh = new Vector4[9]; static readonly Vector3[] a = new Vector3[9];
        static int Id(string n) => Shader.PropertyToID(n); static readonly int iMap = Id("_SkyMap"), iLo = Id("_SkyLow"), iHi = Id("_SkyHigh"), iSh = Id("_TowSH"), iSide = Id("_Side"), iSrc = Id("_Src"), iEnv = Id("_TowEnv"), iUp = Id("_TowUp"), iMid = Id("_TowMid"), iDown = Id("_TowDown");
        static Vector3 V(int k, int i) => new(d[k * Row + i], d[k * Row + i + 1], d[k * Row + i + 2]); static float Lum(Vector3 c) => c.x * .2126f + c.y * .7152f + c.z * .0722f; static Vector3 V(Color c) => new(c.r, c.g, c.b);
        /// Something changed all at once: lightning, a test, a new day.
        public static void Hurry() => hurry = true;
        // Our colour divided by the photograph's own. Brightness all the way, colour only partly: the photographs know things about skies that a palette does not.
        static Vector3 Tint(Vector3 want, Vector3 has, float keep) { float l = Lum(want) / Mathf.Max(Lum(has), 1e-4f); Vector3 r = default; for (int i = 0; i < 3; i++) r[i] = l * Mathf.Pow(Mathf.Clamp(want[i] / Mathf.Max(has[i], 1e-4f) / Mathf.Max(l, 1e-5f), .05f, 20), keep); return r * (Lum(want) / Mathf.Max(1e-5f, Lum(Vector3.Scale(r, has)))); }

        public static void Now(float hour, float cloud, float elev, Vector4 disc, Color top, Color hor, Color ground, Color sun, float sunEl, float flash, float night, float snow)
        {
            if (d == null) { var b = Resources.Load<TextAsset>("Sky"); d = new float[b.bytes.Length / 4]; System.Buffer.BlockCopy(b.bytes, 0, d, 0, b.bytes.Length); }
            int i = 0; while (i + 2 < K.Length && hour > K[i + 1].h) i++; float t = U.Smooth(0, 1, Mathf.InverseLerp(K[i].h, K[i + 1].h, hour)), g = U.Smooth(.15f, .95f, cloud); drift = Time.time * .00022f; float az = Mathf.Atan2(disc.x, disc.z) / (2 * Mathf.PI); for (int j = 0; j < 9; j++) a[j] = default;
            // the ground lights things from below: what the sun and the sky put on it, times how light the ground is
            Vector3 up = default; for (int s = 0; s < 3; s++)
            {
                int k = s == 0 ? K[i].k : s == 1 ? K[i + 1].k : Gray; float w = s == 2 ? g : (1 - g) * (s == 0 ? 1 - t : t); if (s == 1 && k == K[i].k) w = 0; else if (s == 0 && k == K[i + 1].k) w = 1 - g; float keep = s == 2 ? 1 : k is Noon or Late ? .45f : k == Night ? 1 : .6f; Vector3 th = Tint(V(hor), V(k, 1), keep), tt = Tint(V(top) * (s == 2 ? 1.35f : 1), V(k, 4), keep);
                float turn = s == 2 ? drift : az; float e0 = Mathf.Clamp(d[k * Row] / 90, .03f, .9f), e1 = Mathf.Clamp(elev / 90, e0 * .55f, e0 * 1.8f); if (k is Gray or Night) e1 = e0; map[s] = new Vector4(k, w, e0, Mathf.Min(e1, .95f)); lo[s] = th; lo[s].w = turn; hi[s] = tt; if (w <= 0) continue;
                float c = Mathf.Cos(turn * 2 * Mathf.PI), n = Mathf.Sin(turn * 2 * Mathf.PI), c2 = c * c - n * n, n2 = 2 * c * n; Vector3 B(int q) => (Vector3.Scale(th, V(k, 7 + q * 3)) + Vector3.Scale(tt, V(k, 34 + q * 3))) * w;
                // turning a sky about the vertical only mixes these numbers in pairs
                a[0] += B(0); a[2] += B(2); a[6] += B(6); Vector3 x = B(1), z = B(3); a[1] += x * c + z * n; a[3] += z * c - x * n; x = B(4); z = B(5); a[4] += x * c + z * n; a[5] += z * c - x * n; x = B(7); z = B(8); a[7] += x * c2 - z * n2; a[8] += z * c2 + x * n2;
            }
            var fl = new Vector3(.7f, .75f, .95f) * (flash * .5f); a[0] += fl * 1.77f; a[2] += fl * 1.53f; const float K0 = .282095f, K1 = .488603f * 2 / 3, K2 = .25f; up = a[0] * K0 + a[2] * K1 + a[6] * (.315392f * K2 * 2);
            var gr = Vector3.Scale(up + V(sun) * (Mathf.Sin(sunEl * Mathf.Deg2Rad) * .75f), Vector3.Lerp(new Vector3(.20f, .185f, .155f), new Vector3(.62f, .65f, .70f), snow * .7f)) + V(ground) * .10f; Shader.SetGlobalVector("_SkyGround", Vector3.Lerp(V(ground), gr, .8f)); a[0] += gr * 1.7725f; a[2] -= gr * 1.5350f;   // the lower half of the world, all one colour
            var glow = Mathf.Clamp01(night) * new Vector3(.020f, .017f, .018f); a[0] += glow * 3.5449f;     /* a town is never quite dark */
            sh[0] = a[0] * K0; sh[1] = a[1] * K1; sh[2] = a[2] * K1; sh[3] = a[3] * K1; sh[4] = a[4] * (1.092548f * K2); sh[5] = a[5] * (1.092548f * K2); sh[6] = a[6] * (.315392f * K2); sh[7] = a[7] * (1.092548f * K2); sh[8] = a[8] * (.546274f * K2);
            for (int j = 0; j < 9; j++) sh[j] *= 1.4f;     /* light that bounces between buildings, which nobody here works out. Also: faces should be readable against the sun. */
            Shader.SetGlobalVectorArray(iMap, map); Shader.SetGlobalVectorArray(iLo, lo); Shader.SetGlobalVectorArray(iHi, hi); Shader.SetGlobalVectorArray(iSh, sh); Vector4 mid = sh[0] - sh[6]; Shader.SetGlobalVector(iUp, sh[0] + sh[2] + sh[6] * 2); Shader.SetGlobalVector(iMid, mid); Shader.SetGlobalVector(iDown, Vector4.Max(Vector4.zero, sh[0] - sh[2] + sh[6] * 2)); Draw(new Vector4(hour * 60, cloud * 40, flash * 20, snow * 9));
        }
        static void Draw(Vector4 now)
        {
            int want = Gfx.Cur.lite ? 64 : 128; if (!m) { m = new Material(Shader.Find("Hidden/Joe/TowEnv")) { hideFlags = HideFlags.HideAndDontSave }; cb = new CommandBuffer { name = "sky light" }; }
            if (!env || size != want || !env.IsCreated() || !raw.IsCreated())
            {
                if (env) { env.Release(); raw.Release(); Object.Destroy(env); Object.Destroy(raw); } size = want; var f = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
                RenderTexture T(string n) { var r = new RenderTexture(size, size, 0, f, RenderTextureReadWrite.Linear) { name = n, dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear }; r.Create(); return r; } raw = T("sky box"); env = T("sky light"); hurry = true; Shader.SetGlobalTexture(iEnv, env);
            }
            if (hurry) { hurry = false; for (step = 0; step < 7; step++) Do(step); step = 7; last = now; return; }
            if (step >= 7) { rest -= Time.unscaledDeltaTime; if (rest > 0 || (now - last).sqrMagnitude < 1) return; step = 0; last = now; rest = Gfx.Cur.lite ? 1.5f : .4f; } Do(step++);
        }
        // one blur level a frame: nobody notices the sky being three frames late
        static void Do(int s)
        {
            cb.Clear(); int mip = Mathf.Max(0, s - 1), px = size >> mip; for (int f = 0; f < 6; f++) { cb.SetRenderTarget(s == 0 ? raw : env, mip, (CubemapFace)f); cb.SetGlobalVector(iSide, new Vector4(f, px, s <= 1 ? .04f : mip / 5f, size * size)); if (s > 0) cb.SetGlobalTexture(iSrc, raw); cb.DrawProcedural(Matrix4x4.identity, m, s == 0 ? 0 : 1, MeshTopology.Triangles, 3); }
            if (s == 0) cb.GenerateMips(raw); Graphics.ExecuteCommandBuffer(cb);
        }
    }
}
