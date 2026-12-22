using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JoesTowing
{
    /// Everything between the kerb and the back fence.
    public partial class World
    {
        // ---- ground is batched per chunk: solid (lots, drives) and paint (lines, lawns, wires)
        readonly Dictionary<Vector2Int, MB> solid = new(), paint = new(); public readonly List<(Vector3 p, float yaw, Pose pose)> spots = new(); readonly List<(Vector3 p, Quaternion q, float r, int c)> glows = new();
        static Vector2Int Key(float x, float z) => new(Mathf.FloorToInt(x / Chunk), Mathf.FloorToInt(z / Chunk));
        MB Solid(float x, float z) { var k = Key(x, z); if (!solid.TryGetValue(k, out var m)) solid[k] = m = new MB(); return m; }
        MB Paint(float x, float z) { var k = Key(x, z); if (!paint.TryGetValue(k, out var m)) paint[k] = m = new MB(); return m; }
        System.Collections.IEnumerator FlushGround() { int k = 0; foreach (var m in solid.Values) { Lay_(m, "lots", Pour.Flat); if (++k % 24 == 0) yield return null; } solid.Clear(); foreach (var m in paint.Values) { Add(m, Pour.Paint); if (++k % 24 == 0) yield return null; } paint.Clear(); }

        void Lot(float x0, float z0, float x1, float z1, in Mt m, bool stripes = false, bool alongX = true, float y = .05f)
        {
            if (x1 <= x0 || z1 <= z0) return; var mb = Solid((x0 + x1) / 2, (z0 + z1) / 2); mb.Rect(x0, z0, x1, z1, y, m); mb.Quad(new(x0, -.1f, z0), new(x0, y, z0), new(x1, y, z0), new(x1, -.1f, z0), m); mb.Quad(new(x1, -.1f, z1), new(x1, y, z1), new(x0, y, z1), new(x0, -.1f, z1), m); mb.Quad(new(x0, -.1f, z1), new(x0, y, z1), new(x0, y, z0), new(x0, -.1f, z0), m); mb.Quad(new(x1, -.1f, z0), new(x1, y, z0), new(x1, y, z1), new(x1, -.1f, z1), m);
            if (stripes) { var p = Paint((x0 + x1) / 2, (z0 + z1) / 2); if (alongX) for (float x = x0 + 3; x < x1 - 1; x += 3.2f) p.Rect(x, z0 + .5f, x + .11f, Mathf.Min(z0 + 5.5f, z1), y + .018f, Mt.White); else for (float z = z0 + 3; z < z1 - 1; z += 3.2f) p.Rect(x0 + .5f, z, Mathf.Min(x0 + 5.5f, x1), z + .11f, y + .018f, Mt.White); }
        }
        /// A strip of land in front of a kerb. along = metres down the street, depth = metres away from it.
        struct Side
        {
            public int k; public float line, yaw; public bool Ax => k < 2;      // k: 0 faces -z, 1 +z, 2 -x, 3 +x
            public Side(int k, float line) { this.k = k; this.line = line; yaw = k == 0 ? 180 : k == 1 ? 0 : k == 2 ? 270 : 90; }
            public Vector3 P(float along, float depth, float y = 0) => k == 0 ? new(along, y, line + depth) : k == 1 ? new(along, y, line - depth) : k == 2 ? new(line + depth, y, along) : new(line - depth, y, along);
        }
        void Pad(Side s, float a0, float d0, float a1, float d1, in Mt m, float y = .05f) { var p = s.P(a0, d0); var q = s.P(a1, d1); var a = Vector3.Min(p, q); var b = Vector3.Max(p, q); Lot(a.x, a.z, b.x, b.z, m, false, true, y); }
        void Line(Side s, float a0, float d0, float a1, float d1, in Mt m, float y = .07f) { var p = s.P(a0, d0); var q = s.P(a1, d1); var a = Vector3.Min(p, q); var b = Vector3.Max(p, q); Paint(a.x, a.z).Rect(a.x, a.z, b.x, b.z, y, m); for (int i = Mathf.FloorToInt(a.x * 2); i <= Mathf.FloorToInt(b.x * 2); i++) for (int j = Mathf.FloorToInt(a.z * 2); j <= Mathf.FloorToInt(b.z * 2); j++) Bare.Add(new(i, j)); }
        /// Half-metre squares where nothing grows: garden paths and other things painted on the lawn.
        public readonly HashSet<Vector2Int> Bare = new();
        static readonly Mt[] Lawns = { new("#5f7a3a", .08f, 5), new("#74803f", .08f, 5), new("#8a8448", .08f, 5), new("#577238", .08f, 5), new("#968a55", .08f, 5), new("#6a7b41", .08f, 5) };
        static readonly Mt Tar = new("#202124", .28f, 4), Oil = new("#2c2b2c", .5f, 4), Scuff = new("#303135", .3f, 4), LotTar = new("#4c4d50", .2f, 4), LotOld = new("#64635f", .15f, 4), Wire = new("#121316", .2f), Mulch = new("#4a3226", .1f, 13), Red = new("#b7382c", .35f), Blue = new("#2d62a8", .35f), Brick = new("#7d4a38", .2f, 2);

        // ---- parked cars -------------------------------------------------------------------------------------
        class Parked { public string id; public Vector3 p; public float yaw; public int col; public Batch b; public int i; public Matrix4x4 m; public Vehicle live; public bool taken; }
        readonly Dictionary<Vector2Int, List<Parked>> cars = new(); readonly List<Parked> live = new(); float parkT;
        static readonly string[] Lots = { "sedan", "suv", "pickup", "hatch", "van", "sedan", "suv", "pickup", "sports", "classic", "sedan", "minivan" };
        static readonly Color[] CarCol = { new(.80f, .80f, .78f), new(.035f, .035f, .04f), new(.36f, .37f, .38f), new(.13f, .14f, .15f), new(.32f, .03f, .03f), new(.05f, .11f, .27f), new(.50f, .45f, .36f), new(.06f, .15f, .09f), new(.62f, .63f, .64f), new(.28f, .13f, .06f) };
        void ParkCar(Vector3 p, float yaw, string id = null)
        {
            id ??= U.Pick(Lots, rnd); int c = id == "classic" ? 4 : rnd.Next(10); yaw += rnd.R(-2.4f, 2.4f); var b = Put("pk_" + id, p, yaw, 1 + c * .0005f); if (b == null) return; var k = Key(p.x, p.z); if (!cars.TryGetValue(k, out var l)) cars[k] = l = new(); l.Add(new Parked { id = id, p = p, yaw = yaw, col = c, b = b, i = b.m.Count - 1, m = b.m[^1] });
        }
        static readonly Matrix4x4 Gone = Matrix4x4.TRS(new Vector3(0, -500, 0), Quaternion.identity, Vector3.zero);
        /// Instanced cars turn into real physics cars when Joe gets close, and back again when he leaves.
        void ParkedCars()
        {
            if (!ready || !Player.I || (parkT -= Time.fixedDeltaTime) > 0) return; parkT = .05f; var P = Player.I; var pos = P.Pos; var T = TowTruck.Cur; float r = P.inCar ? 11 + Mathf.Min(9, Mathf.Abs(P.inCar.speed) * .7f) : 7; var fw = P.inCar ? P.inCar.rb.linearVelocity * .35f : Vector3.zero; var k = Key(pos.x, pos.z); int made = 0;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (cars.TryGetValue(new Vector2Int(k.x + i, k.y + j), out var l)) foreach (var c in l)
            {
                if (c.live || c.taken || made > 1) continue; if (c.b.m[c.i].m33 == 0 || c.b.m[c.i].lossyScale.x == 0) { c.taken = true; continue; } if (U.FlatDist(c.p, pos + fw) > r && U.FlatDist(c.p, pos) > r && !(T && T.trailer && U.FlatDist(c.p, T.trailer.Pos) < 13)) continue;
                var v = Vehicle.Spawn(Cars.All[c.id], c.p + Vector3.up * .03f, Quaternion.Euler(0, c.yaw, 0), CarCol[c.col].gamma); v.handbrake = true; v.rb.Sleep(); c.live = v; c.b.m[c.i] = Gone; live.Add(c); made++;
            }
            for (int i = live.Count - 1; i >= 0; i--) { var c = live[i]; if (!c.live) { c.b.m[c.i] = c.taken ? Gone : c.m; c.live = null; live.RemoveAt(i); continue; } if (T && T.Has(c.live) || P.inCar == c.live) continue; float d = U.FlatDist(c.live.transform.position, pos); bool still = U.FlatDist(c.live.transform.position, c.p) < .5f && c.live.damage < .02f; if (d > (still ? 34 : 120)) { Destroy(c.live.gameObject); c.live = null; c.b.m[c.i] = c.m; live.RemoveAt(i); } }
        }
        public bool Claim(Vehicle v) { var c = live.Find(x => x.live == v); if (c == null) return false; c.taken = true; live.Remove(c); return true; }
        public void ResetParked() { foreach (var c in live) { if (c.live) Destroy(c.live.gameObject); c.live = null; c.b.m[c.i] = c.m; } live.Clear(); }

        // ---- light pools under street lamps and in front of shops ------------------------------------------------
        Mesh quad; Material[] poolMat; readonly List<Matrix4x4>[] poolM = { new(), new(), new() };
        void Pools(Vector3 cp)
        {
            float n = Sky.I ? Sky.I.night : 0; if (n < .08f) return; if (!quad) { quad = new Mesh { vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, colors32 = new Color32[] { new(255, 255, 255, 255), new(255, 255, 255, 255), new(255, 255, 255, 255), new(255, 255, 255, 255) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; poolMat = new Material[3]; for (int i = 0; i < 3; i++) poolMat[i] = new Material(Lib.fxAdd) { enableInstancing = true }; }
            foreach (var l in poolM) l.Clear(); float rg = 380 * drawScale; foreach (var p in lampPts) { if ((p - cp).sqrMagnitude > rg * rg) continue; float gy = p.y > 11 ? Map.Deck + .06f : .10f; poolM[0].Add(Matrix4x4.TRS(new Vector3(p.x, gy, p.z), Quaternion.identity, new Vector3(9.5f, 1, 9.5f))); if (poolM[0].Count > 480) break; } foreach (var g in glows) { if ((g.p - cp).sqrMagnitude > rg * rg * .6f) continue; if (poolM[g.c].Count < 480) poolM[g.c].Add(Matrix4x4.TRS(g.p, g.q, new Vector3(g.r, 1, g.r * .62f))); }
            Color[] col = { new(1, .62f, .28f, .30f), new(1, .74f, .44f, .26f), new(.45f, .62f, 1, .22f) }; for (int i = 0; i < 3; i++) if (poolM[i].Count > 0) { poolMat[i].SetColor("_Color", col[i] * new Color(1, 1, 1, n)); Graphics.RenderMeshInstanced(new RenderParams(poolMat[i]) { worldBounds = new Bounds(cp, Vector3.one * 3000), layer = Lay.Fx }, quad, 0, poolM[i], poolM[i].Count); }
        }

        // ---- roads -------------------------------------------------------------------------------------------
        void Segment(Street s, float a, float b, Street nextO, Street prevO)
        {
            var mb = new MB(); float hw = s.hw, w = s.Walk; bool deco = !s.ns && s.c == 0 || s.c >= 0 && s.c <= 300 && (s.ns ? s.c : (a + b) / 2) < 0;
            void Strip(float o0, float y0, float o1, float y1, float s0, float s1, in Mt m) => mb.Quad(SP(s, s0, o0, y0), SP(s, s1, o0, y0), SP(s, s1, o1, y1), SP(s, s0, o1, y1), m);
            // tarmac: dirty gutters, polished wheel tracks, an oily strip down the middle of each lane
            Mt T(float k, float gl = 0) { var m = s.major ? Mt.Asphalt : Mt.AsphaltOld; m.c = new Color32((byte)(m.c.r * k), (byte)(m.c.g * k), (byte)(m.c.b * k * .995f), 255); m.smooth += gl; return m; }
            var prof = new List<(float o, Mt m)>(); void Half(int g) { float[] lanes = s.major ? new[] { 1.75f, 5.25f } : new[] { 2.2f }; var l = new List<(float, Mt)> { (0, T(1.02f)) }; foreach (var c in lanes) { l.Add((c - 1.35f, T(1.05f))); l.Add((c - .85f, T(.84f, .10f))); l.Add((c - .35f, T(1))); l.Add((c, T(.88f, .06f))); l.Add((c + .35f, T(1))); l.Add((c + .85f, T(.84f, .10f))); l.Add((c + 1.35f, T(1.05f))); } l.Add((hw - .3f, T(.92f))); l.Add((hw, T(.62f))); foreach (var (o, m) in l) if (g > 0 || o > 0) prof.Add((o * g, m)); }
            Half(-1); Half(1); prof.Sort((x, y) => x.o.CompareTo(y.o)); float mid = (a + b) / 2; for (int i = 0; i + 1 < prof.Count; i++) for (int h = 0; h < 2; h++) { float s0 = h == 0 ? a : mid, s1 = h == 0 ? mid : b; mb.Blend(SP(s, s0, prof[i].o), SP(s, s1, prof[i].o), SP(s, s1, prof[i + 1].o), SP(s, s0, prof[i + 1].o), prof[i].m, prof[i + 1].m); }
            foreach (var g in new[] { -1f, 1f })
            {
                if (g < 0) { Strip(-hw - .18f, .13f, -hw, .13f, a, b, Mt.Curb); Strip(-hw, .13f, -hw, 0, a, b, Mt.Curb); Strip(-hw - w, .13f, -hw - .18f, .13f, a, b, Mt.Walk); Strip(-hw - w, -.2f, -hw - w, .13f, a, b, Mt.Walk); }
                else { Strip(hw, .13f, hw + .18f, .13f, a, b, Mt.Curb); Strip(hw, 0, hw, .13f, a, b, Mt.Curb); Strip(hw + .18f, .13f, hw + w, .13f, a, b, Mt.Walk); Strip(hw + w, .13f, hw + w, -.2f, a, b, Mt.Walk); }
                // sidewalk joints, plus a brick edge where the city got a grant
                for (float q = a + 1.5f; q < b; q += 3f) Strip(g > 0 ? hw + .2f : -hw - w, .134f, g > 0 ? hw + w : -hw - .2f, .134f, q, q + .05f, Mt.Curb); if (deco) Strip(g > 0 ? hw + .2f : -hw - .95f, .136f, g > 0 ? hw + .95f : -hw - .2f, .136f, a, b, Brick);
            }
            const float y = .018f; int R(int n) => rnd.Next(n);
            if (s.major)
            {
                Strip(-.22f, y, -.10f, y, a + 2, b - 2, Mt.Yellow); Strip(.10f, y, .22f, y, a + 2, b - 2, Mt.Yellow); for (float q = a + 4; q < b - 24; q += 9) { if (q < a + 22) continue; Strip(-3.56f, y, -3.44f, y, q, q + 3, Mt.White); Strip(3.44f, y, 3.56f, y, q, q + 3, Mt.White); } Strip(3.44f, y, 3.56f, y, b - 22, b - 1, Mt.White); Strip(-3.56f, y, -3.44f, y, a + 1, a + 22, Mt.White); Strip(3.44f, y, 3.56f, y, a + 4, a + 22, Mt.White); Strip(-3.56f, y, -3.44f, y, b - 22, b - 4, Mt.White);
                Strip(-hw + .3f, y, -.4f, y, a + .2f, a + .7f, Mt.White); Strip(.4f, y, hw - .3f, y, b - .7f, b - .2f, Mt.White); Arrow(1.75f, b - 9, 1, nextO.major ? -1 : 0); Arrow(5.25f, b - 9, 1, nextO.major ? 1 : 0); Arrow(-1.75f, a + 9, -1, prevO.major ? -1 : 0); Arrow(-5.25f, a + 9, -1, prevO.major ? 1 : 0);
            }
            else { for (float q = a + 6; q < b - 6; q += 12) Strip(-.06f, y, .06f, y, q, q + 3, Mt.Yellow); Strip(.4f, y, hw - .3f, y, b - .9f, b - .5f, Mt.White); Strip(-hw + .3f, y, -.4f, y, a + .5f, a + .9f, Mt.White); }
            void Arrow(float o, float q, int dir, int turn)
            {
                Vector3 A(float x, float z) => SP(s, q + z * dir, o + x * dir, y + .002f); void Tri(Vector3 p0, Vector3 p1, Vector3 p2) { if (Vector3.Cross(p1 - p0, p2 - p0).y < 0) (p1, p2) = (p2, p1); mb.Quad(p0, p1, p2, p2, Mt.White); } void Qd(float x0, float z0, float x1, float z1) { Tri(A(x0, z0), A(x0, z1), A(x1, z1)); Tri(A(x0, z0), A(x1, z1), A(x1, z0)); }
                if (turn == 0) { Qd(-.09f, -1.4f, .09f, .6f); Tri(A(-.42f, .5f), A(0, 1.7f), A(.42f, .5f)); } else { Qd(-.09f, -1.4f, .09f, .7f); Qd(turn > 0 ? 0 : -.6f, .5f, turn > 0 ? .6f : 0, .75f); Tri(A(turn * .55f, .15f), A(turn * 1.25f, .62f), A(turn * .55f, 1.1f)); }
            }
            // patches, tar snakes, manholes, skids: this is Tulsa after all
            for (int i = 0; i < (b - a) / 26; i++) { float q = rnd.R(a + 5, b - 8), o = rnd.R(-hw + .6f, hw - 3); var m = R(3) == 0 ? Scuff : R(2) == 0 ? LotOld : LotTar; Strip(o, y * .55f, o + rnd.R(.9f, 2.6f), y * .55f, q, q + rnd.R(1.2f, 6), m); }
            for (int i = 0; i < (b - a) / 13; i++) { float q = rnd.R(a + 3, b - 12), o = rnd.R(-hw + .5f, hw - .5f), dx = rnd.R(-.1f, .1f), th = rnd.R(.03f, .07f); bool across = R(3) == 0; for (int k = 0; k < 9; k++) { float q1 = q + (across ? rnd.R(-.15f, .15f) : rnd.R(.5f, 1.1f)), o1 = Mathf.Clamp(o + (across ? rnd.R(.4f, .8f) : dx + rnd.R(-.22f, .22f)), -hw + .2f, hw - .2f); var p0 = SP(s, q, o, y * .75f); var p1 = SP(s, q1, o1, y * .75f); var d = Vector3.Cross(Vector3.up, (p1 - p0).normalized) * th; if ((p1 - p0).sqrMagnitude > .01f) mb.Quad(p0 - d, p1 - d, p1 + d, p0 + d, Tar); q = q1; o = o1; } }
            for (float q = a + rnd.R(12, 30); q < b - 10; q += rnd.R(38, 70)) Put("manhole", SP(s, q, U.Pick(new[] { -1.75f, 1.75f, s.major ? 4.9f : 1.4f }, rnd), .002f), rnd.Next(180)); if (R(3) == 0) { float q = rnd.R(a + 8, b - 24), o = rnd.R(-hw + 2, hw - 3); foreach (var e in new[] { 0f, 1.5f }) for (int k = 0; k < 8; k++) Strip(o + e + k * k * .012f, y * .6f, o + e + .2f + k * k * .012f, y * .6f, q + k * 1.4f, q + k * 1.4f + 1.45f, Scuff); }
            foreach (var g in new[] { -1f, 1f }) for (float q = a + 20; q < b - 15; q += 58) Strip(g > 0 ? hw - .5f : -hw + .08f, y, g > 0 ? hw - .08f : -hw + .5f, y, q, q + 1.1f, Mt.Black);
            // bridge over the river
            float q0 = 1e9f, q1b = -1e9f; for (float q = a; q <= b; q += 4) { var p = SP(s, q, 0); if (Map.Height(p.x + (s.ns ? 12 : 0), p.z + (s.ns ? 0 : 12)) < -.6f) { q0 = Mathf.Min(q0, q); q1b = Mathf.Max(q1b, q); } }
            if (q1b > q0)
            {
                q0 -= 6; q1b += 6; float e = hw + w; foreach (var g in new[] { -1f, 1f }) { var p0 = SP(s, q0, g * e, -1.3f); var p1 = SP(s, q1b, g * (e + .4f), 1.05f); mb.Box(Vector3.Min(p0, p1), Vector3.Max(p0, p1), Mt.Barrier, true); }
                mb.Quad(SP(s, q0, e, -1.2f), SP(s, q1b, e, -1.2f), SP(s, q1b, -e, -1.2f), SP(s, q0, -e, -1.2f), Mt.Barrier); for (float q = q0 + 14; q < q1b - 6; q += 22) { var p0 = SP(s, q - 1, -e + 1, -9); var p1 = SP(s, q + 1, e - 1, -1.2f); mb.Box(Vector3.Min(p0, p1), Vector3.Max(p0, p1), Mt.Concrete); }
            }
            Lay_(mb, s.name, Pour.Flat);
        }
        /// Sagging cable, drawn as two crossed ribbons.
        void Cable(Vector3 a, Vector3 b, float sag, float th = .017f)
        {
            var mb = Paint((a.x + b.x) / 2, (a.z + b.z) / 2); int n = 8; var d = (b - a).Flat().normalized; var r = Vector3.Cross(Vector3.up, d) * th; var u = Vector3.up * th; Vector3 P(int i) { float t = i / (float)n; return Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t); }
            for (int i = 0; i < n; i++) { Vector3 p = P(i), q = P(i + 1); mb.Quad(p - u, p + u, q + u, q - u, Wire); mb.Quad(q - u, q + u, p + u, p - u, Wire); mb.Quad(p + r, q + r, q - r, p - r, Wire); }
        }

        // ---- blocks -------------------------------------------------------------------------------------------
        static readonly string[] Main = { "st_pawn", "st_donut", "st_watch", "st_guitar", "st_bbq", "st_bail", "st_laundry", "st_barber", "st_theater", "st_books", "st_liquor", "st_vac", "st_diner", "st_antique", "st_taxi", "st_deco", "st_empty", "brownstone" }; int mainI, muI, firmI; static readonly string[] Firms = { "BEIGE & ASSOCIATES", "MEETINGS, INC.", "LAWYERS UPON LAWYERS", "OIL-ISH ENERGY CO.", "SYNERGY, PROBABLY", "NOBODY KNOWS, LLC", "SPREADSHEETS & SONS", "THE OTHER OFFICE" };
        static readonly string[] Road = { "bz_pharmacy", "bz_carwash", "strip", "gas", "burger", "bz_lube", "bz_bank", "bz_mattress", "bz_urgent", "bz_drivein", "bz_cars", "apartments", "church", "bz_hotel", "bz_grocery", "bz_school", "bz_fire", "diner", "repairshop", "bz_firework", "office1", "bz_storage", "gas", "strip" }; int roadI;
        static readonly string[] Works = { "warehouse", "oiltank", "warehouse", "refinery", "repairshop", "bz_storage", "warehouse" };
        static readonly HashSet<string> Poles = new() { "bz_pharmacy", "bz_carwash", "bz_grocery", "bz_lube", "bz_bank", "bz_storage", "bz_mattress", "bz_urgent", "bz_drivein", "bz_cars", "bz_firework", "bz_hotel", "gas", "burger", "diner", "strip", "motel" };

        void Block(float bx, float bz)
        {
            float x1 = bx + 150, z1 = bz + 150, cx = bx + 75, cz = bz + 75; Street W = StreetOn(true, bx, bz, z1), E = StreetOn(true, x1, bz, z1), S = StreetOn(false, bz, bx, x1), N = StreetOn(false, z1, bx, x1); if (W == null && E == null && S == null && N == null) return;
            bool downtown = cx < 0 && cz > 0 && cz < 300, west = cx < -500, north = cz > 300, south = cz < -1200, works = west || north; double roll = rnd.NextDouble();
            if (downtown) { Downtown(cx, cz); return; } if (roll < .055 && !west) { Park(bx + 14, bz + 14, x1 - 14, z1 - 14); return; }
            bool clear = Mathf.Abs(Map.HwyDist(cx, cz)) > 95 && Map.RiverDist(cx, cz, out _) > 170;
            // a back lane through the middle of the block
            float ew = W != null ? W.hw + W.Walk : 9, ee = E != null ? E.hw + E.Walk : 9; bool lane = clear && (W != null || E != null) && Free(bx + 12, cz - 3, x1 - 12, cz + 3); if (lane) { Lot(bx + (W != null ? ew - .3f : 14), cz - 2.6f, x1 - (E != null ? ee - .3f : 14), cz + 2.6f, works ? Mt.Gravel : Mt.AsphaltOld, y: .06f); Take(bx + ew, cz - 3.2f, x1 - ee, cz + 3.2f); for (float q = bx + 20; q < x1 - 20; q += rnd.R(9, 18)) Paint(q, cz).Rect(q, cz - rnd.R(0, 2.2f), q + rnd.R(1, 5), cz + rnd.R(.2f, 2.2f), .072f, rnd.Next(2) == 0 ? Scuff : LotTar); }
            var sides = new List<(Street s, Side d)>(); if (S != null) sides.Add((S, new Side(0, bz))); if (N != null) sides.Add((N, new Side(1, z1))); if (W != null) sides.Add((W, new Side(2, bx))); if (E != null) sides.Add((E, new Side(3, x1))); sides.Sort((a, b) => b.s.major.CompareTo(a.s.major));
            foreach (var (s, d) in sides) { float a0 = (d.Ax ? bx : bz) + 13, a1 = (d.Ax ? x1 : z1) - 13; bool r66 = !s.ns && s.c == 0; Row(d, s.hw + s.Walk, a0, a1, s.major ? r66 ? 2 : works ? 3 : 1 : works ? 3 : 0, s, west, south); }
            if (lane) { if (works) YardJunk(bx + 34, cz + 6, x1 - 34, cz + 34); else { Row(new Side(0, cz), 3.4f, bx + 16, x1 - 16, 0, null, west, south); Row(new Side(1, cz), 3.4f, bx + 16, x1 - 16, 0, null, west, south); } }
            for (int i = 0; i < 16; i++) { float x = rnd.R(bx + 12, x1 - 12), z = rnd.R(bz + 12, z1 - 12); TryPut(works ? U.Pick(new[] { "tree4", "weeds", "weeds", "tree2", "tires", "pallets" }, rnd) : U.Pick(new[] { "tree1", "tree6", "tree3", "tree5", "shrub", "tree1", "tree4", "weeds" }, rnd), x, z, rnd.Next(360), -.6f); }
            if (rnd.Next(3) == 0) Hubcap(rnd.R(bx + 20, x1 - 20), rnd.R(bz + 20, z1 - 20));
        }
        /// Fill one side of a street. mode: 0 houses, 1 roadside businesses, 2 old main street, 3 industrial
        void Row(Side d, float edge, float len0, float len1, int mode, Street s, bool west, bool south)
        {
            float q = len0 + (mode == 2 ? 0 : rnd.R(0, 4)); int run = 0; for (int guard = 0; guard < 40 && q < len1; guard++)
            {
                string m; bool main = false; if (mode == 2) { main = run++ % 8 < 6; m = main ? Main[mainI++ % Main.Length] : U.Pick(new[] { "gas", "motel", "diner", "burger", "bz_drivein", "bz_cars" }, rnd); }
                else if (mode == 1) m = rnd.NextDouble() < (south ? .55 : .8) ? Road[roadI++ % Road.Length] : House(west, south); else if (mode == 3) m = s != null && s.major || rnd.Next(3) > 0 ? U.Pick(Works, rnd) : U.Pick(new[] { "trailerhome", "house1", "warehouse" }, rnd); else m = House(west, south);
                var f = Foot(m, d.yaw); float w = d.Ax ? f.size.x : f.size.z, dep = d.Ax ? f.size.z : f.size.x; if (q + w > len1) { q += 7; continue; } bool house = m.StartsWith("house") || m == "trailerhome";
                float park = house ? s == null ? rnd.R(5, 6.5f) : rnd.R(6, 10) : main ? .15f : m switch { "gas" => 4, "bz_school" or "church" or "bz_fire" => 12, "refinery" or "oiltank" => 8, "bz_grocery" => 26, "bz_cars" => 21, _ => 13.5f }; float along = q + w / 2 - (d.Ax ? f.center.x : f.center.z); float front = edge + park, ff = d.k == 0 ? -f.min.z : d.k == 1 ? f.max.z : d.k == 2 ? -f.min.x : f.max.x; var p = d.P(along, front + ff);
                if (TryPut(m, p.x, p.z, d.yaw, house ? 1.2f : main ? 0 : .8f))
                {
                    if (house) Homestead(d, m, q, w, edge, front, dep, along, s); else if (main) { MainStreet(d, m, q, w, edge, front + dep); if (run % 8 is 1 or 6 && muI++ % 3 == 0) { var cb = Lib.Cols(m)[0].extents; int sg = run % 8 == 1 ? -1 : 1; Put("mu" + (muI / 3 % 3 + 1), d.P(along + sg * (cb.x + .05f), front + ff - cb.z + 6.3f, .9f), sg > 0 ? 90 : 270); } } else if (m == "refinery" || m == "oiltank") Pad(d, q - 1, edge, q + w + 1, front + dep + 1, Mt.Gravel); else Business(d, m, q, w, edge, park, front, dep, s);
                    q += w + (house ? rnd.R(5, 9) : main ? .06f : rnd.R(3, 7));
                }
                else q += main ? 4 : 6;
            }
        }
        string House(bool west, bool south) => west ? U.Pick(new[] { "trailerhome", "house1", "trailerhome" }, rnd) : south ? U.Pick(new[] { "house2", "house3", "house2", "house3", "house1" }, rnd) : U.Pick(new[] { "house1", "house2", "house3", "house1", "house3", "trailerhome" }, rnd);
        bool Loose(string m, Vector3 p, float yaw, float r = .8f) { if (!Free(p.x - r, p.z - r, p.x + r, p.z + r) || Map.OnStreet(p.x, p.z, .3f) || Mathf.Abs(Map.HwyDist(p.x, p.z)) < 27 || Mathf.Abs(Map.Height(p.x, p.z)) > .4f) return false; Put(m, p, yaw); Reserve(p, r * .7f, r * .7f); return true; }
        void Fences(string m, Side d, float a0, float a1, float dep) { for (float a = a0 + 2; a <= a1 - 1.5f; a += 4) { var p = d.P(a, dep); if (Free(p.x - .5f, p.z - .5f, p.x + .5f, p.z + .5f) && !Map.OnStreet(p.x, p.z, 1)) Put(m, p, d.Ax ? 0 : 90); } }
        void FenceSide(string m, Side d, float a, float d0, float d1) { for (float q = d0 + 2; q <= d1 - 1.5f; q += 4) { var p = d.P(a, q); if (Free(p.x - .4f, p.z - .4f, p.x + .4f, p.z + .4f) && !Map.OnStreet(p.x, p.z, 1)) Put(m, p, d.Ax ? 90 : 0); } }

        void Homestead(Side d, string m, float q, float w, float edge, float front, float dep, float along, Street s)
        {
            float hs = d.k is 0 or 3 ? 1 : -1; bool trailer = m == "trailerhome"; var lawn = Lawns[rnd.Next(Lawns.Length)]; var lp0 = d.P(q - 2.4f, edge); var lp1 = d.P(q + w + 2.4f, front + dep + 9); float back = front + dep, yaw = d.yaw;
            { var a = Vector3.Min(lp0, lp1); var b = Vector3.Max(lp0, lp1); Paint(a.x, a.z).Rect(a.x, a.z, b.x, b.z, .012f, trailer && rnd.Next(2) == 0 ? Mt.Dirt : lawn); }
            // drive, path to the door, a car that mostly runs
            float dw = m == "house2" ? along + 3.4f * hs : q + 1.2f; Pad(d, dw - 1.6f, edge - .1f, dw + 1.6f, front + (m == "house2" ? 1 : 3), rnd.Next(5) == 0 ? Mt.Gravel : Mt.Concrete, .045f); Line(d, along - .55f, edge, along + .55f, front + 1, Mt.Walk, .05f); if (rnd.Next(3) > 0) Line(d, dw - .4f, edge + 1.5f, dw + .3f, edge + 3.2f, Oil, .06f);
            bool job = s != null && rnd.Next(6) == 0; if (job) lots.Add(d.P(dw, edge + 3.4f) + Vector3.up * (yaw + 400)); else if (rnd.Next(10) < 7) ParkCar(d.P(dw, edge + 3.1f, .05f), yaw + (rnd.Next(3) == 0 ? 0 : 180), trailer && rnd.Next(4) == 0 ? "classic" : null);
            if (s != null) { Put("mailbox", d.P(dw + 2.4f, s.hw + .7f, .1f), yaw); if (rnd.Next(3) == 0) Loose("bins", d.P(dw - 2.3f, edge + .6f), yaw + rnd.Next(-15, 15), .5f); }
            // front garden
            float fx = along + (dw < along ? 3.2f : -3.2f); if (rnd.Next(2) == 0) Loose("flowers", d.P(fx, front - .9f), yaw, .4f); else Loose("hedge", d.P(fx, front - .7f), yaw, .4f);
            int gag = rnd.Next(26); if (gag == 0) Loose("sofa", d.P(q + w * .7f, edge + 2.4f), yaw + rnd.Next(-30, 30)); else if (gag < 3) Loose("flamingo", d.P(q + w * .75f, edge + 2), yaw); else if (gag < 5) Loose("gnome", d.P(q + w * .7f, front - 1.6f), yaw, .3f); else if (gag == 5) Loose("flagpole", d.P(q + w * .8f, edge + 2.4f), yaw + 90); else if (gag < 8) Loose("projectcar", d.P(q + w * .72f, edge + 3.4f), yaw + 80, 2); else if (gag < 11) Loose("hoop", d.P(dw - 2.1f, edge + 1.8f), yaw + 90, .4f);
            if (rnd.Next(5) < 3) Loose(U.Pick(new[] { "tree1", "tree6", "tree3", "tree5", "tree2" }, rnd), d.P(q + w * rnd.R(.55f, .95f), edge + rnd.R(2, 3.6f)), rnd.Next(360), 1);
            if (rnd.Next(5) == 0) spots.Add((d.P(along + 1.6f, front - 2.2f), yaw + rnd.Next(-40, 40), U.Pick(new[] { Pose.Hips, Pose.Phone, Pose.Wave, Pose.Stand, Pose.Crouch }, rnd)));
            // back yard
            string fence = trailer ? "fence" : U.Pick(new[] { "fencewood", "fencewood", "fencewood", "fence", "fencepicket" }, rnd); float yd = back + 9.5f; if (rnd.Next(6) > 0) { Fences(fence, d, q - 2.4f, q + w + 2.4f, yd); FenceSide(fence, d, q - 2.6f, back - 2, yd); FenceSide(fence, d, q + w + 2.6f, back - 2, yd); }
            string toy = U.Pick(new[] { "pool", "trampoline", "swingset", "shed", "shed", "picnic", "" }, rnd); if (toy != "") Loose(toy, d.P(q + w * .28f, back + 5), yaw + 180, 2.2f); if (rnd.Next(3) == 0) { Loose("grill", d.P(along + 1, back + 2), yaw, .4f); if (rnd.Next(2) == 0) spots.Add((d.P(along + 1.9f, back + 2), yaw + 90, Pose.Carry)); } if (rnd.Next(4) == 0) Loose("woodpile", d.P(q + w * .8f, back + .8f), yaw, .5f); if (rnd.Next(4) > 0) Loose(U.Pick(new[] { "tree3", "tree6", "tree1", "tree5", "tree4" }, rnd), d.P(q + w * .78f, back + 6), rnd.Next(360), 1);
        }
        void MainStreet(Side d, string m, float q, float w, float edge, float back)
        {
            Pad(d, q, edge, q + w + .06f, edge + 3.6f, Mt.Walk, .045f); float c = q + w / 2, y = .13f; if (m != "st_empty") glows.Add((d.P(c, edge - .6f, .16f), Quaternion.Euler(0, d.yaw, 0), w * .62f, m is "st_laundry" or "st_liquor" ? 2 : 1)); int r = rnd.Next(9);
            string pr = r switch { 0 => "bench", 1 => "trashcan", 2 => "newsbox", 3 => "planter", 4 => "bikerack", 5 => "bench", 6 => "vending", _ => "" }; if (pr == "vending") Put(pr, d.P(q + w - .9f, edge - .4f, y), d.yaw); else if (pr != "") Put(pr, d.P(q + 1.6f, edge - (pr is "planter" ? 1.3f : .55f), y), d.yaw); for (float a = q + 2; a < q + w - 1; a += 5.5f) Put("meter", d.P(a, edge - 2.2f, y), d.yaw);
            if (rnd.Next(3) == 0) spots.Add((d.P(c + rnd.R(-2, 2), edge - .8f, y), d.yaw + rnd.Next(-60, 60), U.Pick(new[] { Pose.Phone, Pose.Stand, Pose.Hips, Pose.Point }, rnd))); if (m is "st_diner" or "st_books") spots.Add((d.P(c + w * .3f + .72f, edge - 1.35f, y + .1f), d.yaw - 90, Pose.Sit));
            // the alley behind
            Pad(d, q, back, q + w, back + 9, LotOld, .045f); if (rnd.Next(2) == 0) Loose("dumpster", d.P(q + w * .7f, back + 1.6f), d.yaw + 180, .9f); if (rnd.Next(3) == 0) Loose("pallets", d.P(q + w * .3f, back + 1), d.yaw, .6f); if (rnd.Next(2) == 0) ParkCar(d.P(q + 2.2f, back + 5.8f, .05f), d.yaw + 180); if (m == "st_empty") Loose("weeds", d.P(q + 1, back + 2), 0, .4f);
        }
        void Business(Side d, string m, float q, float w, float edge, float park, float front, float dep, Street s)
        {
            float a0 = q - 1, a1 = q + w + 1, back = front + dep; Pad(d, a0, edge, a1, back + 3.5f, rnd.Next(3) == 0 ? LotOld : LotTar); // green strip + kerb along the street, with two ways in
            float g0 = a0 + 7, g1 = a1 - 7; if (g1 - g0 > 3) { Pad(d, g0, edge + .1f, g1, edge + 1.7f, Mt.Curb, .17f); Line(d, g0 + .18f, edge + .28f, g1 - .18f, edge + 1.52f, Mulch, .175f); for (float a = g0 + 1; a < g1 - .6f; a += rnd.R(2.2f, 4)) Put(rnd.Next(5) == 0 ? "tree2" : "shrub", d.P(a, edge + .9f, .17f), rnd.Next(360), rnd.R(.55f, .85f)); }
            if (m == "church") churches.Add(d.P(q + w / 2, edge)); if (m == "office1") texts.Add((Lib.Text3D(Firms[firmI++ % Firms.Length], 2f, Color.white, root, d.P(q + w / 2, front + 2.55f, 32.9f), Quaternion.Euler(0, d.yaw + 180, 0)), d.P(q + w / 2, front)));
            if (Poles.Contains(m)) Put("py_" + m, d.P(m == "bz_school" ? q + 3 : a0 + 2.2f, edge + 1.6f, .05f), d.yaw + 90); glows.Add((d.P(q + w / 2, front - 1.5f, .09f), Quaternion.Euler(0, d.yaw, 0), Mathf.Min(w * .6f, 15), rnd.Next(4) == 0 ? 2 : 1));
            if (m == "gas") { if (rnd.Next(2) == 0) lots.Add(d.P(q + w - 3, edge + 3.5f) + Vector3.up * (d.yaw + 490)); return; }
            // painted stalls, nose in
            float st = front - 6.2f, aisle = 5.6f; bool cars = m == "bz_cars"; void Stalls(float dd, float yaw, double full, bool one) { bool gave = false; int n = Mathf.FloorToInt((a1 - a0 - 5) / 2.9f); for (int i = 0; i <= n; i++) { float a = a0 + 2.5f + i * 2.9f; Line(d, a, dd, a + .1f, dd + 5, Mt.White, .068f); if (i == n) break; if (m == "bz_drivein") continue; if (one && !gave && (i == n / 2)) { gave = true; lots.Add(d.P(a + 1.45f, dd + 2.6f) + Vector3.up * (yaw + 400)); continue; } if (one && i == n - 1) { Line(d, a + .2f, dd + .3f, a + 2.7f, dd + 4.8f, Blue, .066f); Put("sg_nopark", d.P(a + 1.45f, dd + 5.5f, .05f), d.yaw); continue; } if (rnd.NextDouble() < full) ParkCar(d.P(a + 1.45f, dd + 2.6f, .05f), yaw + (rnd.Next(6) == 0 ? 180 : 0)); else if (rnd.Next(3) == 0) Line(d, a + 1.1f, dd + 1.5f, a + 1.9f, dd + 3, Oil, .064f); } }
            if (park > 10) { Stalls(st, d.yaw + 180, cars ? .9 : .5, !cars); if (park > 18) Stalls(edge + 3.2f, d.yaw, cars ? .95 : .4, false); if (park > 24) Stalls(edge + 9.4f, d.yaw + 180, .45, false); }
            if (m is "church" or "bz_school") Put("flagpole", d.P(q + 2.5f, front - 3.5f, .05f), d.yaw + 90); if (cars) { Put("pennants", d.P(q + w / 2, edge + 2.2f, .05f), d.yaw); Put("pennants", d.P(q + w / 2, edge + 12.4f, .05f), d.yaw); Put("tubeman", d.P(a1 - 2, edge + 2.6f, .05f), d.yaw); } else if (m is "bz_mattress" or "bz_carwash" or "bz_firework") Put("tubeman", d.P(a1 - 2, edge + 2.4f, .05f), d.yaw);
            if (m is "bz_grocery" or "strip" or "bz_pharmacy") { for (int i = 0; i < 3; i++) spots.Add((d.P(q + w * rnd.R(.2f, .8f), front - 1.2f, .05f), d.yaw + rnd.Next(-90, 90), U.Pick(new[] { Pose.Phone, Pose.Carry, Pose.Hips, Pose.Wave }, rnd))); }
            for (float a = a0 + 5; a < a1 - 3; a += 24) Loose("streetlight", d.P(a, edge + 2.4f, .05f), d.yaw + 180, .2f);
            // round the back
            Loose("dumpster", d.P(a0 + 2.4f, back + 1.8f), d.yaw + 180, .7f); if (rnd.Next(2) == 0) Loose("pallets", d.P(a0 + 5, back + 1.2f), d.yaw + 10, .5f); if (rnd.Next(3) == 0) Loose("tires", d.P(a1 - 2, back + 1.5f), 0, .6f); if (rnd.Next(2) == 0) ParkCar(d.P(a1 - 5, back + 1.8f, .05f), d.yaw + 90, U.Pick(new[] { "van", "pickup", "boxtruck" }, rnd)); Fences("fencewood", d, a0, a1, back + 3.8f); Reserve(d.P((a0 + a1) / 2, back + 1.8f), d.Ax ? w / 2 : 1.6f, d.Ax ? 1.6f : w / 2); var ec = d.P((a0 + a1) / 2, edge + park / 2); Reserve(ec, d.Ax ? w / 2 + .8f : park / 2, d.Ax ? park / 2 : w / 2 + .8f);
            if (rnd.Next(3) == 0 && w < 30) { var mp = d.P(a1 - .85f, front + dep * .5f, .0f); }
        }
        void YardJunk(float x0, float z0, float x1, float z1)
        {
            if (!Free(x0, z0, x1, z1)) { z1 = z0 + 12; if (!Free(x0, z0, x1, z1)) return; } Lot(x0, z0, x1, z1, Mt.Gravel); for (float x = x0 + 2; x < x1; x += 4) { Put("fence", new Vector3(x, .05f, z1), 0); if (x < cxGate(x0, x1) - 5 || x > cxGate(x0, x1) + 5) Put("fence", new Vector3(x, .05f, z0), 0); } for (float z = z0 + 2; z < z1; z += 4) { Put("fence", new Vector3(x0, .05f, z), 90); Put("fence", new Vector3(x1, .05f, z), 90); }
            for (int i = 0; i < 14; i++) { float x = rnd.R(x0 + 7, x1 - 7), z = rnd.R(z0 + 7, z1 - 7); string m = U.Pick(new[] { "container", "container", "pipes", "container", "tires", "pallets", "barrel", "projectcar" }, rnd); float r = m is "container" ? 6.4f : m == "pipes" ? 4.8f : 1.2f; if (!Free(x - r, z - (m == "container" ? 1.6f : r), x + r, z + (m == "container" ? 1.6f : r))) continue; Put(m, new Vector3(x, .05f, z), 90); if (m == "container" && rnd.Next(3) == 0) Put(m, new Vector3(x + rnd.R(-.4f, .4f), 2.75f, z), 90); Take(x - r, z - (m == "container" ? 1.6f : r), x + r, z + (m == "container" ? 1.6f : r)); }
            for (int i = 0; i < 4; i++) { float x = rnd.R(x0 + 6, x1 - 6), z = z0 + 4; if (Free(x - 1.5f, z - 3, x + 1.5f, z + 3)) { ParkCar(new Vector3(x, .05f, z), 0, U.Pick(new[] { "pickup", "boxtruck", "van" }, rnd)); Take(x - 1.5f, z - 3, x + 1.5f, z + 3); } } Take(x0, z0, x1, z1);
        }
        /// Joe's place. Forty years of Uncle Dub never throwing anything away.
        void Yard()
        {
            void P(string m, float x, float z, float yaw, float y = .05f, float sc = 1) => Put(m, new Vector3(x, y, z), yaw, sc); void Car(string id, float x, float z, float yaw) => ParkCar(new Vector3(x, .05f, z), yaw, id);
            // junk row down the west fence, customers' cars down the east
            for (int i = 0; i < 6; i++) { float z = -19 - i * 7.6f; if (i == 2) { P("projectcar", 190.5f, z, 86); continue; } if (i is 1 or 4) { P("tires", 189, z - 1, i * 40); P("pallets", 192, z + 1, 12); P("barrel", 190.6f, z + 1.6f, 0); continue; } Car(new[] { "sedan", "", "", "van", "", "pickup" }[i], 190.8f, z, 90); } for (int i = 0; i < 4; i++) Car(null, 273.4f, -18 - i * 3.3f, 270); P("container", 270.5f, -45, 0); P("container", 270.8f, -45.2f, 1, 2.75f); P("projectcar", 262, -67, 95); P("pipes", 252.5f, -66.6f, 90, .05f, .7f); P("tires", 247, -69, 0); P("tires", 245, -69.4f, 50); P("pallets", 257, -69, 5); P("woodpile", 240, -70, 0);
            for (int i = 0; i < 4; i++) P("tires", 199.5f + i * 1.9f, -70, i * 33); P("vending", 204.2f, -48.6f, 0); P("picnic", 199, -44, 20); P("grill", 197, -41.4f, 0); P("trashcan", 206, -46.8f, 0); P("bins", 201, -61, 90); P("hoop", 196, -66, 90); P("flagpole", 205, -13.5f, 90); P("sg_66", 246.5f, -8.6f, 0, .13f); P("tree6", 191, -13.6f, 40); P("tree3", 274, -68.5f, 110); P("tree1", 196.5f, -69.5f, 10); P("weeds", 188, -30, 0); P("weeds", 276, -52, 0); P("weeds", 188.4f, -58, 90); P("weeds", 266, -70, 50); P("weeds", 224, -70.4f, 10); P("flamingo", 208.4f, -14, 20); P("gnome", 210.6f, -15, 0); P("flowers", 207.5f, -11.6f, 0); P("streetlight", 249, -62.5f, 0); P("streetlight", 188.5f, -42, 90); P("bench", 217, -49.4f, 0);
            for (int i = 0; i < 4; i++) P("barrel", 266.4f, -53 - i * .75f, 0); P("cone", 243.6f, -12, 0); P("cone", 211.6f, -12, 0); P("pennants", 196, -10.6f, 0); P("pennants", 266, -10.6f, 0); P("pennants", 254, -10.6f, 0); var mb = Paint(232, -40); var rut = new Mt("#74695a", .12f, 13); var oil = new Mt("#3f382f", .4f, 13);
            foreach (var x in new[] { 229.5f, 231.4f, 236.6f, 238.5f }) mb.Rect(x, -58, x + .55f, -9.7f, .058f, rut); foreach (var z in new[] { -33f, -31.1f }) mb.Rect(238.5f, z, 268, z + .5f, .058f, rut); for (int i = 0; i < 16; i++) { float x = rnd.R(204, 266), z = rnd.R(-60, -14); mb.Rect(x, z, x + rnd.R(.4f, 1.5f), z + rnd.R(.4f, 1.6f), .06f, i % 3 == 0 ? rut : oil); }
            Cable(new Vector3(205, 5.2f, -47.6f), new Vector3(188.5f, 7.4f, -42), .9f); // Dub's wiring
            // the enemy
            foreach (var x in new[] { 207f, 249f }) { P("planter", x, 14, 0); P("tubeman", x, 17.5f, 180); } for (int i = 0; i < 3; i++) Car(i == 1 ? "sports" : "suv", 206.6f, 26 + i * 4, 90); P("hedge", 212, 12.4f, 0); P("hedge", 244, 12.4f, 0); P("decolamp", 214, 13, 0); P("decolamp", 242, 13, 0);
        }
        /// Highway tarmac with polished tracks and grimy shoulders.
        void HwyTop(MB mb, List<Vector3> path, List<Vector3> right, float hw)
        {
            Mt T(float k, float gl = 0) { var m = Mt.Asphalt; m.c = new Color32((byte)(m.c.r * k), (byte)(m.c.g * k), (byte)(m.c.b * k), 255); m.smooth += gl; return m; } var pr = new List<(float o, Mt m)>(); foreach (var g in new[] { -1f, 1f }) { pr.Add((g * hw, T(.72f))); pr.Add((g * 10, T(1.04f))); foreach (var c in new[] { 3.1f, 6.9f }) { pr.Add((g * (c + 1.5f), T(1.08f))); pr.Add((g * (c + .85f), T(.84f, .1f))); pr.Add((g * c, T(1))); pr.Add((g * (c - .85f), T(.84f, .1f))); pr.Add((g * (c - 1.5f), T(1.08f))); } pr.Add((g * .4f, T(.66f))); } pr.Sort((a, b) => a.o.CompareTo(b.o));
            for (int i = 0; i + 1 < path.Count; i++) for (int k = 0; k + 1 < pr.Count; k++) mb.Blend(path[i] + right[i] * pr[k].o, path[i + 1] + right[i + 1] * pr[k].o, path[i + 1] + right[i + 1] * pr[k + 1].o, path[i] + right[i] * pr[k + 1].o, pr[k].m, pr[k + 1].m);
            for (int i = 0; i + 1 < path.Count; i++) { var d = (path[i + 1] - path[i]).normalized; if (i % 3 == 0) { var a = path[i] + Vector3.up * .008f; mb.Quad(a - right[i] * hw, a - right[i] * hw + d * .12f, a + right[i] * hw + d * .12f, a + right[i] * hw, Tar); } if (rnd.Next(4) == 0) { float o = rnd.R(-9.5f, 8), w = rnd.R(.8f, 2.6f); var a = path[i] + right[i] * o + Vector3.up * .010f; float l = rnd.R(2, 7); mb.Quad(a, a + d * l, a + d * l + right[i] * w, a + right[i] * w, rnd.Next(2) == 0 ? LotTar : Scuff); } if (rnd.Next(9) == 0) { float o = (rnd.Next(2) * 2 - 1) * rnd.R(9.2f, 10.8f); var a = path[i] + right[i] * o + Vector3.up * .02f; var u = right[i] * .22f; mb.Quad(a - u, a - u + d * rnd.R(.4f, 1.1f), a + u + d * rnd.R(.4f, 1.1f), a + u, Mt.Black); } foreach (var g in new[] { -1f, 1f }) if (i % 2 == 0) for (int q = 0; q < 8; q++) { var a = path[i] + right[i] * (g * 9.3f) + d * q + Vector3.up * .008f; mb.Quad(a, a + d * .3f, a + d * .3f + right[i] * .4f, a + right[i] * .4f, Scuff); } }
        }
        static float cxGate(float a, float b) => (a + b) / 2;

        void Downtown(float cx, float cz)
        {
            float O(bool ns, float c, float f, float t) { var st = StreetOn(ns, c, f, t); return st == null ? 66 : 75 - st.hw - st.Walk + .03f; } Lot(cx - O(true, cx - 75, cz - 75, cz + 75), cz - O(false, cz - 75, cx - 75, cx + 75), cx + O(true, cx + 75, cz - 75, cz + 75), cz + O(false, cz + 75, cx - 75, cx + 75), Mt.Walk, y: .13f); bool Is(float a, float b) => Mathf.Abs(cx - a) < 5 && Mathf.Abs(cz - b) < 5; if (Is(-375, 75)) { Put("arena", Map.Arena, 180); Ring(cx, cz); return; }
            string[] t = Is(-225, 225) ? new[] { "tower_glass", "mid1", "deco4", "garage", "", "mid2", "mid3", "deco1", "mid5" } : Is(-225, 75) ? new[] { "deco1", "mid4", "deco2", "mid5", "garage", "office1", "tower_bok", "mid1", "deco3" } : Is(-75, 75) ? new[] { "deco3", "mid3", "deco4", "mid2", "", "mid5", "deco2", "mid1", "office2" } : Is(-75, 225) ? new[] { "", "", "deco1", "mid5", "mid1", "office1", "brownstone", "mid3", "mid4" } : Is(-375, 225) ? new[] { "office2", "mid1", "deco4", "mid5", "garage", "mid3", "deco3", "mid2", "mid1" } : new[] { "office1", "mid5", "deco2", "mid3", "garage", "mid1", "mid4", "deco4", "brownstone" };
            for (int i = 0; i < 9; i++) { if (t[i] == "") continue; int c = i % 3 - 1, r = 1 - i / 3; float yaw = r > 0 ? 0 : r < 0 ? 180 : c < 0 ? 270 : 90; var f = Foot(t[i], yaw); float lim = 63, x = cx + c * 44, z = cz + r * 44; x = Mathf.Clamp(x, cx - lim - f.min.x, cx + lim - f.max.x); z = Mathf.Clamp(z, cz - lim - f.min.z, cz + lim - f.max.z); if (!Free(x + f.min.x, z + f.min.z, x + f.max.x, z + f.max.z)) continue; TryPut(t[i], x, z, yaw, 0, true); glows.Add((new Vector3(x + c * f.extents.x, .16f, z + r * f.extents.z), Quaternion.Euler(0, yaw, 0), 13, 1)); }
            Ring(cx, cz); for (int i = 0; i < 9; i++) { float x = rnd.R(cx - 50, cx + 50), z = rnd.R(cz - 50, cz + 50); string m = U.Pick(new[] { "dumpster", "pallets", "planter", "bench", "trashcan", "picnic" }, rnd); if (Free(x - 2, z - 2, x + 2, z + 2)) { Put(m, new Vector3(x, .05f, z), rnd.Next(4) * 90); Reserve(new Vector3(x, 0, z), 2, 2); } }
        }
        /// Furniture around a downtown block.
        void Ring(float cx, float cz)
        {
            for (int k = 0; k < 4; k++) { var d = new Side(k, k == 0 ? cz - 66 : k == 1 ? cz + 66 : k == 2 ? cx - 66 : cx + 66); float c = d.Ax ? cx : cz; int i = 0; for (float a = c - 58; a < c + 58; a += 7.2f, i++) { string m = (i % 4) switch { 0 => "tree5", 1 => U.Pick(new[] { "bench", "newsbox", "trashcan", "planter", "bikerack", "sigbox" }, rnd), 2 => "decolamp", _ => U.Pick(new[] { "planter", "trashcan", "bench", "" }, rnd) }; if (m == "") continue; var p = d.P(a, m is "tree5" or "decolamp" ? .2f : 1.0f, .05f); if (!Free(p.x - .8f, p.z - .8f, p.x + .8f, p.z + .8f)) continue; if (m == "tree5") Paint(p.x, p.z).Rect(p.x - .8f, p.z - .8f, p.x + .8f, p.z + .8f, .066f, Mulch); Put(m, p, d.yaw, m == "tree5" ? .72f : 1); Reserve(p, .5f, .5f); if (rnd.Next(5) == 0) spots.Add((d.P(a + 2.5f, 1.2f, .05f), d.yaw + rnd.Next(-90, 90), U.Pick(new[] { Pose.Phone, Pose.Stand, Pose.Point, Pose.Hips }, rnd))); } }
        }
        void Park(float x0, float z0, float x1, float z1)
        {
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; parks.Add(new Vector3(cx, 0, cz)); var mb = Paint(cx, cz); mb.Rect(x0 - 3, z0 - 3, x1 + 3, z1 + 3, .012f, Lawns[0]); mb.Rect(cx - 1.3f, z0 - 3, cx + 1.3f, z1 + 3, .03f, Mt.Walk); mb.Rect(x0 - 3, cz - 1.3f, x1 + 3, cz + 1.3f, .034f, Mt.Walk); Hubcap(cx + 6, cz + 6);
            void Item(string m, float x, float z, float yaw, float r) { if (Free(x - r, z - r, x + r, z + r)) { Put(m, new Vector3(x, .02f, z), yaw); Reserve(new Vector3(x, 0, z), r, r); } } Item("swingset", cx + 18, cz + 16, 30, 2.5f); Item("swingset", cx + 24, cz + 12, 30, 2.5f); Item("flagpole", cx - 4, cz - 4, 90, .6f); Item("hoop", cx - 26, cz + 22, 180, .8f); Lot(cx - 34, cz + 10, cx - 18, cz + 21, Mt.Concrete, y: .04f); Take(cx - 34, cz + 10, cx - 18, cz + 21); for (int i = 0; i < 5; i++) { Item("picnic", cx + 14 + i * 6.5f, cz - 16 - (i % 2) * 5, i * 23, 1.4f); Item("grill", cx + 16.6f + i * 6.5f, cz - 14 - (i % 2) * 5, 0, .4f); } for (int i = 0; i < 6; i++) Item("flowers", cx + (i % 2 == 0 ? 3 : -3), cz + (i - 2.5f) * 13, 90, .8f);
            spots.Add((new Vector3(cx + 17, .02f, cz - 13.4f), 200, Pose.Carry)); spots.Add((new Vector3(cx + 23, .02f, cz - 19), 80, Pose.Cheer)); spots.Add((new Vector3(cx - 26, .04f, cz + 17), 0, Pose.Cheer)); spots.Add((new Vector3(cx + 4, .02f, cz + 9), 40, Pose.Wave)); spots.Add((new Vector3(cx - 24, .04f, cz + 13), 30, Pose.Hips));
            for (int i = 0; i < 46; i++) { float x = rnd.R(x0 - 2, x1 + 2), z = rnd.R(z0 - 2, z1 + 2); if (Mathf.Abs(x - cx) < 4 || Mathf.Abs(z - cz) < 4) continue; TryPut(U.Pick(new[] { "tree1", "tree3", "tree6", "tree5", "tree4", "shrub" }, rnd), x, z, rnd.Next(360), -1.2f); }
            for (int i = 0; i < 8; i++) { float o = (i < 4 ? 1 : -1) * (10 + i % 4 * 11); Put("bench", new Vector3(cx + (i % 2 == 0 ? 2.4f : -2.4f), .02f, cz + o), i % 2 == 0 ? 270 : 90); if (i % 2 == 0) Put("decolamp", new Vector3(cx + 2, .02f, cz + o + 4), 0); }
        }

        void StreetFurniture()
        {
            var wires = new List<Vector3>(); foreach (var s in Map.streets)
            {
                bool old = !s.ns && s.c == 0, dt0 = s.c >= -451 && s.ns && s.c < 0 && s.a >= -1 && s.b <= 301; int k = 0; wires.Clear(); float lastQ = -1e9f; Vector3 last = default; for (float q = s.a + 24; q < s.b - 16; q += s.major ? 38 : 46, k++)
                {
                    bool bad = false; foreach (var o in Map.streets) if (o.ns != s.ns && Mathf.Abs(o.c - q) < o.hw + 9 && s.c >= o.a - 10 && s.c <= o.b + 10) bad = true; float g = k % 2 == 0 ? 1 : -1; var p = SP(s, q, g * (s.hw + .7f), .12f); if (bad || Mathf.Abs(Map.HwyDist(p.x, p.z)) < 27) continue; var inward = s.ns ? new Vector3(-g, 0, 0) : new Vector3(0, 0, g); float yaw = Quaternion.LookRotation(inward).eulerAngles.y, outw = yaw + 180;
                    bool dt = dt0 || !s.ns && s.c >= -1 && s.c <= 301 && q > -470 && q < 8; bool strip = old && q > -470 && q < 2110; if (s.major && !dt) { if (strip) { Put("decolamp", p, yaw + 90); Put("decolamp", SP(s, q + 19, -g * (s.hw + .7f), .12f), yaw + 90); } else Put("streetlight", p, yaw); }
                    // power lines
                    if (!strip && !dt && Map.RiverDist(p.x, p.z, out _) > 60) { var u = SP(s, q + 5, s.major ? -(s.hw + s.Walk - .35f) : s.hw + .8f, .1f); float yy = s.ns ? 0 : 90; Put("utilpole", u, yy); if (q - lastQ < 130) { var r = s.ns ? Vector3.right : Vector3.back; foreach (var o in new[] { -1.2f, -.5f, .5f, 1.2f }) Cable(last + r * o + Vector3.up * 9.45f, u + r * o + Vector3.up * 9.45f, (q - lastQ) * .016f); Cable(last + r * .2f + Vector3.up * 7.6f, u + r * .2f + Vector3.up * 7.6f, (q - lastQ) * .022f, .028f); Cable(last - r * .2f + Vector3.up * 7.0f, u - r * .2f + Vector3.up * 7.0f, (q - lastQ) * .026f, .032f); } last = u; lastQ = q; }
                    if (rnd.Next(6) == 0) Put("hydrant", SP(s, q + 9, s.hw + .6f, .12f), yaw); if (rnd.Next(5) == 0) { float h = rnd.Next(2) * 2 - 1; string sg = old ? "sg_66" : U.Pick(new[] { "sg_speed", "sg_speed", "sg_nopark", "sg_hole", "sg_deer" }, rnd); Put(sg, SP(s, q + 14, h * (s.hw + .5f), .12f), s.ns ? h > 0 ? 180 : 0 : h > 0 ? 270 : 90); }
                    if (s.major && k % 6 == 3 && !strip) { var b = SP(s, q + 15, g * (s.hw + s.Walk - .9f), .13f); if (Free(b.x - 1.6f, b.z - 1.6f, b.x + 1.6f, b.z + 1.6f)) { Put("busstop", b, yaw); spots.Add((b + Quaternion.Euler(0, yaw, 0) * new Vector3(1.9f, 0, .5f), yaw, U.Pick(new[] { Pose.Phone, Pose.Stand, Pose.Hips }, rnd))); spots.Add((b + Quaternion.Euler(0, yaw, 0) * new Vector3(-.6f, .12f, -.1f), yaw, Pose.Sit)); } }
                    for (int h = -1; h <= 1; h += 2) if (rnd.Next(3) > 0 && !strip) { var t = SP(s, q + rnd.R(8, 20), h * (s.hw + s.Walk + 1.6f)); if (Map.RiverDist(t.x, t.z, out _) > 90 && Free(t.x - .6f, t.z - .6f, t.x + .6f, t.z + .6f) && Mathf.Abs(Map.HwyDist(t.x, t.z)) > 30) { Put(U.Pick(new[] { "tree1", "tree5", "tree2", "tree6" }, rnd), t, rnd.Next(360), rnd.R(.75f, 1.05f)); Reserve(t, .5f, .5f); } }
                    if (rnd.Next(46) == 0) for (int c = 0; c < 6; c++) Put("cone", SP(s, q + c * 2.4f, s.hw - 1.5f), 0);      // cones guarding nothing, as is tradition
                }
            }
            foreach (var n in signals) if (rnd.Next(2) == 0) Put("sigbox", n + new Vector3(-10.4f, .13f, 10.4f), 180);
        }
    }
}
