using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    public class Street { public string name; public bool ns, major; public float c, a, b, hw; public float Walk => major ? 2.6f : 2f; }
    public class Node { public int id; public Vector3 p; public List<Edge> outs = new(); public bool signal, stop; public int xs, zs; }
    public class Edge { public Node a, b; public Vector3[] pts; public float len, speed; public string name; public int lanes; public bool hwy, ramp; public float cost; }
    public class Interchange { public int side; public float at; public string cross; }

    /// The layout of Tulsa, squeezed so that one mile is 300 metres. +x is east, +z is north.
    public static class Map
    {
        public const float Mile = 300, Deck = 7f, DeckHW = 11.6f, WaterY = -4.3f;
        public const float X0 = -1500, X1 = 2560, Z0 = -2300, Z1 = 1020;          // playable limits
        public static readonly List<Street> streets = new(); public static readonly List<Node> nodes = new(); public static readonly List<Edge> edges = new(); public static readonly List<Interchange> ramps = new();
        static readonly Vector2[] river = { new(-1700, -20), new(-1300, -30), new(-1000, -60), new(-640, -130), new(-420, -290), new(-335, -600), new(-350, -1050), new(-300, -1500), new(-190, -1850), new(-20, -2150), new(150, -2500) };
        public static Vector2[] RiverPts => river;

        // --- named spots
        public static readonly Vector3 Shop = new(228, 0, -44), ShopRoad = new(228, 0, -2), Rival = new(228, 0, 38), Driller = new(944, 0, -346), Whale = new(2290, 0, 90), Arena = new(-375, 0, 75), Hands = new(372, 0, -1868), PrayerTower = new(452, 0, -1960), DriveIn = new(1720, 0, 218), Auction = new(1690, 0, -1290), Scrap = new(-905, 0, 235), Universe = new(-75, 0, 262);
        public static readonly (string name, Vector3 p, float yaw)[] Drops =
        {
            ("Joe's Yard", new Vector3(258, 0, -34), 180), ("Wrench Connection (Harvard)", new Vector3(576, 0, -480), 90), ("Wrench Connection (Memorial)", new Vector3(1524, 0, -780), 270), ("Wrench Connection (Peoria)", new Vector3(24, 0, -1380), 270), ("Sooner Auto Auction", new Vector3(1690, 0, -1240), 180), ("Scrap Daddy's Salvage", new Vector3(-905, 0, 270), 0),
        };

        public static void Build()
        {
            if (streets.Count > 0) return;
            void NS(string n, float x, float a, float b, bool major = true, float hw = 7) => streets.Add(new Street { name = n, ns = true, c = x, a = a, b = b, major = major, hw = hw });
            void EW(string n, float z, float a, float b, bool major = true, float hw = 7) => streets.Add(new Street { name = n, ns = false, c = z, a = a, b = b, major = major, hw = hw });
            string[] av = { "Peoria Ave", "Lewis Ave", "Harvard Ave", "Yale Ave", "Sheridan Rd", "Memorial Dr", "Mingo Rd", "Garnett Rd" }; for (int i = 0; i < 8; i++) NS(av[i], i * 300, -1800, 600);
            NS("Union Ave", -1050, -1800, 600); NS("Denver Ave", -450, 0, 300); NS("Boulder Ave", -300, 0, 300); NS("Boston Ave", -150, 0, 300);
            EW("Pine St", 600, -1050, 2100); EW("Admiral Blvd", 300, -450, 2100); EW("11th St / Route 66", 0, -450, 2100); EW("21st St", -300, -1050, 2100); EW("31st St", -600, 0, 2100); EW("41st St", -900, 0, 2100); EW("51st St", -1200, -1050, 2100); EW("61st St", -1500, 0, 2100); EW("71st St", -1800, -1050, 2100);
            string[] ln = { "Pothole Ln", "Delaware Ave", "Pittsburg Ave", "Hudson Ave", "Lakewood Ave", "85th East Ave" }; for (int i = 0; i < 6; i++) { NS(ln[i], 150 + i * 300, -900, 300, false, 4.6f); NS(ln[i], 150 + i * 300, -1800, -1200, false, 4.6f); }
            EW("3rd St", 150, -450, 1800, false, 4.6f); EW("15th St", -150, 0, 1800, false, 4.6f); EW("26th St", -450, 0, 1800, false, 4.6f); EW("36th St", -750, 0, 1800, false, 4.6f); EW("56th St", -1350, 0, 2100, false, 4.6f); EW("66th St", -1650, 0, 2100, false, 4.6f);
            void IC(int side, float at, string n) => ramps.Add(new Interchange { side = side, at = at, cross = n });
            IC(0, 0, "Peoria Ave"); IC(0, 600, "Harvard Ave"); IC(0, 1200, "Sheridan Rd"); IC(1, 0, "11th St"); IC(1, -600, "31st St"); IC(2, 1500, "Memorial Dr"); IC(2, 900, "Yale Ave"); IC(2, 300, "Lewis Ave"); IC(3, -300, "21st St");
            Graph();
        }

        // ------------------------------------------------------------ highway loop (rounded rectangle)
        const float CX = 600, CZ = -300, HX = 1350, HZ = 750, RAD = 180;
        static float LX => 2 * (HX - RAD); static float LZ => 2 * (HZ - RAD); static float ARC => RAD * Mathf.PI / 2; public static float LoopLen => 2 * LX + 2 * LZ + 4 * ARC;
        /// Clockwise from the north-west corner; the right-hand side points into the loop.
        public static void LoopAt(float s, out Vector3 p, out Vector3 dir)
        {
            s = Mathf.Repeat(s, LoopLen); float hx = HX - RAD, hz = HZ - RAD; Vector3 o = new(CX, Deck, CZ);
            for (int i = 0; i < 4; i++)
            {
                float l = i % 2 == 0 ? LX : LZ; Vector3 d = i == 0 ? Vector3.right : i == 1 ? Vector3.back : i == 2 ? Vector3.left : Vector3.forward; Vector3 a = i == 0 ? new(-hx, 0, HZ) : i == 1 ? new(HX, 0, hz) : i == 2 ? new(hx, 0, -HZ) : new(-HX, 0, -hz);
                if (s <= l) { p = o + a + d * s; dir = d; return; }
                s -= l; var r = Quaternion.Euler(0, 90, 0) * d;
                if (s <= ARC) { var q = Quaternion.Euler(0, s / RAD * Mathf.Rad2Deg, 0); p = o + a + d * l + r * RAD - q * r * RAD; dir = q * d; return; }
                s -= ARC;
            }
            p = o + new Vector3(-hx, 0, HZ); dir = Vector3.right;
        }
        /// The guardrail has holes where people keep driving through it. Nearest hole to s.
        public static float Gap(float s) { int n = Mathf.CeilToInt(LoopLen / 8); float st = LoopLen / n; int i = Mathf.RoundToInt((s / st - 5.5f) / 12) * 12 + 5; return Mathf.Repeat((i + .5f) * st, LoopLen); }
        public static float LoopS(int side, float at) => side switch { 0 => at - (CX - (HX - RAD)), 1 => LX + ARC + (CZ + HZ - RAD - at), 2 => LX + LZ + 2 * ARC + (CX + HX - RAD - at), _ => 2 * LX + LZ + 3 * ARC + (at - (CZ - (HZ - RAD))) };
        public static string HwyName(int side) => side switch { 0 => "I-244", 1 => "US-169", 2 => "I-44", _ => "US-75" };
        /// Signed distance to the highway centreline: negative inside the loop.
        public static float HwyDist(float x, float z) { float qx = Mathf.Abs(x - CX) - (HX - RAD), qz = Mathf.Abs(z - CZ) - (HZ - RAD); return Mathf.Min(Mathf.Max(qx, qz), 0) + new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude - RAD; }
        /// Which straight side we are beside and the coordinate along it.
        static void SideOf(float x, float z, out int side, out float at)
        {
            float dn = Mathf.Abs(z - (CZ + HZ)), ds = Mathf.Abs(z - (CZ - HZ)), de = Mathf.Abs(x - (CX + HX)), dw = Mathf.Abs(x - (CX - HX)); float m = Mathf.Min(Mathf.Min(dn, ds), Mathf.Min(de, dw)); if (m == dn) { side = 0; at = x; } else if (m == de) { side = 1; at = z; } else if (m == ds) { side = 2; at = x; } else { side = 3; at = z; }
        }
        public const float RU0 = 8, RU1 = 40, RU2 = 150, RU3 = 205, RHW = 3.4f;
        public static float RampOff(float u) => u > RU2 ? Mathf.Lerp(15.6f, 6.9f, U.Smooth(RU2, RU3, u)) : Mathf.Lerp(21f, 15.6f, U.Smooth(RU1, RU2, u));
        public static float RampH(float u) => Deck * U.Smooth(RU1 - 4, RU2 - 6, u);
        public static bool Crossing(float x, float z, float margin, out Street st)
        {   // is a street passing under the highway here?
            SideOf(x, z, out int side, out float at); foreach (var s in streets) if (s.major && s.ns == (side % 2 == 0) && Mathf.Abs(s.c - at) < margin && s.a < (side == 0 ? CZ + HZ : side == 2 ? CZ - HZ : side == 1 ? CX + HX : CX - HX) && s.b > (side == 0 ? CZ + HZ : side == 2 ? CZ - HZ : side == 1 ? CX + HX : CX - HX)) { st = s; return true; }
            st = null; return false;
        }

        // ------------------------------------------------------------ terrain
        public static float RiverDist(float x, float z, out float along)
        {
            float best = 1e9f; along = 0; float acc = 0; var p = new Vector2(x, z);
            for (int i = 0; i + 1 < river.Length; i++) { var a = river[i]; var d = river[i + 1] - a; float l = d.magnitude; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / (l * l)); float q = (p - a - d * t).magnitude; if (q < best) { best = q; along = acc + t * l; } acc += l; }
            return best;
        }
        public static float Hills(float x, float z)
        {
            float o = Mathf.Max(Mathf.Max(-1100 - x, x - 2160), Mathf.Max(-1860 - z, z - 660)); float h = 0; float k = U.Smooth(0, 260, o);
            if (k > 0) h += k * (Mathf.PerlinNoise(x * .0041f + 31.7f, z * .0041f + 11.3f) * 26 - 5 + Mathf.PerlinNoise(x * .017f, z * .017f) * 3);
            float dt = Mathf.Sqrt((x + 690) * (x + 690) + (z + 1500) * (z + 1500)) / 275; if (dt < 1) { float q = 1 - dt * dt; h += q * q * (46 + 9 * Mathf.PerlinNoise(x * .02f, z * .02f)); }      // Turkey Mountain
            float dw = Mathf.Sqrt((x - 2290) * (x - 2290) + (z - 118) * (z - 118)); if (dw < 190) h *= U.Smooth(46, 190, dw); if (dw < 60) h = Mathf.Lerp(-3.2f, h, U.Smooth(24, 34, dw));                                             // the Blue Whale's pond
            return h;
        }
        public static float Height(float x, float z)
        {
            float h = Hills(x, z); float rd = RiverDist(x, z, out _); if (rd < 100) h = Mathf.Lerp(-7.5f, h, U.Smooth(42, 78, rd));
            float hd = HwyDist(x, z), d = Mathf.Abs(hd);
            if (d < 48 && rd > 62)
            {
                if (Crossing(x, z, 12.6f, out _)) return -.14f;
                float e = Mathf.Max(h, (Deck - .12f) * (1 - U.Smooth(DeckHW + .6f, DeckHW + 17, d))); SideOf(x, z, out int side, out float at);
                foreach (var r in ramps) if (r.side == side)
                {
                    float u = Mathf.Abs(at - r.at); if (u > RU2 + 6) continue; float ro = RampOff(u), rh = RampH(u); float dd = d - ro;
                    if (Mathf.Abs(dd) <= RHW + 1.2f) e = rh - .16f; else if (dd < 0) e = Mathf.Lerp(Deck - .25f, rh - .16f, U.Smooth(DeckHW + .4f, ro - RHW - .8f, d)); else e = Mathf.Max(h, rh * (1 - U.Smooth(0, Mathf.Max(4, rh * 2.1f), dd - RHW - 1.2f)) - .05f);
                    if (d < DeckHW) e = Deck - .25f;
                }
                h = Mathf.Lerp(e, h, U.Smooth(62, 78, rd) < 1 && rd < 78 ? 1 - U.Smooth(62, 78, rd) : 0);
            }
            if (Mathf.Abs(h) < 1.2f) foreach (var s in streets) { float q = s.ns ? x - s.c : z - s.c, l = s.ns ? z : x; if (Mathf.Abs(q) < s.hw + s.Walk && l > s.a - s.hw - 2 && l < s.b + s.hw + 2) return Mathf.Min(h, -.14f); }
            return h;
        }
        public static bool OnStreet(float x, float z, float m) { foreach (var s in streets) { float q = s.ns ? x - s.c : z - s.c, l = s.ns ? z : x; if (Mathf.Abs(q) < s.hw + m && l > s.a - s.hw - m && l < s.b + s.hw + m) return true; } return false; }

        // ------------------------------------------------------------ road graph
        static Node NodeAt(Vector3 p) { foreach (var n in nodes) if ((n.p - p).sqrMagnitude < 4) return n; var q = new Node { id = nodes.Count, p = p }; nodes.Add(q); return q; }
        static Edge Link(Node a, Node b, List<Vector3> pts, float speed, string name, int lanes)
        {
            var e = new Edge { a = a, b = b, pts = pts.ToArray(), speed = speed, name = name, lanes = lanes }; for (int i = 0; i + 1 < e.pts.Length; i++) e.len += Vector3.Distance(e.pts[i], e.pts[i + 1]); e.cost = e.len / speed; a.outs.Add(e); edges.Add(e); return e;
        }
        static void Graph()
        {
            var extra = new Dictionary<Street, List<float>>();
            foreach (var r in ramps) foreach (var s in streets) if (s.major && s.name.StartsWith(r.cross) && s.ns == (r.side % 2 == 0)) { float ax = r.side == 0 ? CZ + HZ : r.side == 1 ? CX + HX : r.side == 2 ? CZ - HZ : CX - HX; if (!extra.ContainsKey(s)) extra[s] = new List<float>(); extra[s].Add(ax - 21); extra[s].Add(ax + 21); }
            foreach (var s in streets)
            {
                var pts = new List<float>(); foreach (var o in streets) if (o.ns != s.ns && o.c >= s.a - 1 && o.c <= s.b + 1 && s.c >= o.a - 1 && s.c <= o.b + 1) pts.Add(o.c);
                if (extra.TryGetValue(s, out var ex)) pts.AddRange(ex); pts.Sort();
                for (int i = 0; i + 1 < pts.Count; i++) if (pts[i + 1] - pts[i] > 1)
                {
                    Vector3 a = s.ns ? new(s.c, 0, pts[i]) : new(pts[i], 0, s.c), b = s.ns ? new(s.c, 0, pts[i + 1]) : new(pts[i + 1], 0, s.c); var na = NodeAt(a); var nb = NodeAt(b); float off = s.major ? 3.5f : 2.2f; var r = Vector3.Cross(Vector3.up, (b - a).normalized); var d = (b - a).normalized; float trim = Mathf.Min(9, (b - a).magnitude * .3f); float sp = s.major ? 14 : 9;
                    Link(na, nb, new() { a + r * off + d * trim, b + r * off - d * trim }, sp, s.name, s.major ? 2 : 1); Link(nb, na, new() { b - r * off - d * trim, a - r * off + d * trim }, sp, s.name, s.major ? 2 : 1);
                }
            }
            foreach (var n in nodes) { int maj = 0, all = 0; foreach (var s in streets) { float q = s.ns ? n.p.x - s.c : n.p.z - s.c, l = s.ns ? n.p.z : n.p.x; if (Mathf.Abs(q) < 1 && l >= s.a - 1 && l <= s.b + 1) { all++; if (s.major) maj++; } } n.signal = maj >= 2 && n.outs.Count >= 3; n.stop = !n.signal && all >= 2; }
            // highway: two one-way rings, broken at every ramp
            for (int dir = 0; dir < 2; dir++)
            {
                float sg = dir == 0 ? 1 : -1; var br = new List<(float s, Interchange ic, bool exit)>(); foreach (var r in ramps) { float c = LoopS(r.side, r.at); br.Add((c - sg * RU3, r, true)); br.Add((c + sg * RU3, r, false)); }
                br.Sort((a, b) => sg * a.s.CompareTo(b.s) > 0 ? 1 : -1); var hn = new List<Node>(); float lane = 5.0f;
                Vector3 At(float s, float off) { LoopAt(s, out var p, out var d); var r = Vector3.Cross(Vector3.up, d); return p + r * off * sg; }
                foreach (var b in br) { var p = At(b.s, lane); var n = new Node { id = nodes.Count, p = p }; nodes.Add(n); hn.Add(n); }
                for (int i = 0; i < br.Count; i++)
                {
                    int j = (i + 1) % br.Count; float s0 = br[i].s, s1 = br[j].s; if (sg > 0 && s1 <= s0) s1 += LoopLen; if (sg < 0 && s1 >= s0) s1 -= LoopLen; var pts = new List<Vector3>(); int k = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(s1 - s0) / 14)); for (int q = 0; q <= k; q++) pts.Add(At(Mathf.Lerp(s0, s1, q / (float)k), lane));
                    LoopAt((s0 + s1) / 2, out var mp, out _); SideOf(mp.x, mp.z, out int side, out _); var e = Link(hn[i], hn[j], pts, 27, HwyName(side), 2); e.hwy = true;
                    // ramp to/from the cross street
                    var ic = br[i].ic; float c = LoopS(ic.side, ic.at); var rp = new List<Vector3>(); for (int q = 0; q <= 18; q++) { float u = Mathf.Lerp(RU3, RU0 + 3, q / 18f); LoopAt(c + (br[i].exit ? -sg : sg) * u, out var p, out var d); var r = Vector3.Cross(Vector3.up, d) * sg; p.y = RampH(u); rp.Add(p + r * RampOff(u)); }
                    LoopAt(c, out var cp, out var cd); cp.y = 0; var end = NodeAt(cp + Vector3.Cross(Vector3.up, cd) * sg * 21); if (br[i].exit) { var x = Link(hn[i], end, rp, 15, "Exit: " + ic.cross, 1); x.ramp = true; } else { rp.Reverse(); var x = Link(end, hn[i], rp, 15, "Ramp to " + HwyName(ic.side), 1); x.ramp = true; }
                }
            }
        }
        public static Edge NearestEdge(Vector3 p, out float along, out Vector3 on, bool drivableOnly = true)
        {
            Edge best = null; float bd = 1e9f; along = 0; on = p;
            foreach (var e in edges)
            {
                float acc = 0; for (int i = 0; i + 1 < e.pts.Length; i++)
                {
                    var a = e.pts[i]; var d = e.pts[i + 1] - a; float l = d.magnitude; if (l < .01f) continue; if ((a - p).sqrMagnitude > (l + 80) * (l + 80) && bd < 80) { acc += l; continue; }
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / (l * l)); var q = a + d * t; var dv = p - q; dv.y *= 3; float dd = dv.sqrMagnitude; if (dd < bd * bd) { bd = Mathf.Sqrt(dd); best = e; along = acc + t * l; on = q; } acc += l;
                }
            }
            return best;
        }
        public static Vector3 Along(Edge e, float s, out Vector3 dir)
        {
            for (int i = 0; i + 1 < e.pts.Length; i++) { var d = e.pts[i + 1] - e.pts[i]; float l = d.magnitude; if (s <= l || i + 2 == e.pts.Length) { dir = d / l; return e.pts[i] + dir * Mathf.Min(s, l); } s -= l; }
            dir = Vector3.forward; return e.pts[0];
        }
        static float[] dist; static Edge[] prev; static readonly List<int> open = new();
        /// GPS. Returns points to follow, in order.
        public static List<Vector3> Route(Vector3 from, Vector3 to, Vector3 heading, List<Edge> used = null)
        {
            var res = new List<Vector3>(); var e0 = NearestEdge(from, out float s0, out var on0); var e1 = NearestEdge(to, out float s1, out var on1); if (e0 == null || e1 == null) return res;
            // prefer the lane that already points our way
            var rev = e0.b.outs.Find(e => e.b == e0.a && !e.hwy && !e.ramp); if (rev != null) { Along(e0, s0, out var d); if (Vector3.Dot(d, heading) < -.2f) { e0 = rev; s0 = Mathf.Clamp(e0.len - s0, 0, e0.len); } }
            var rev1 = e1.b.outs.Find(e => e.b == e1.a && !e.hwy && !e.ramp);
            if (e0 == e1 && s1 >= s0) { res.Add(Along(e0, s0, out _)); res.Add(on1); used?.Add(e0); return res; }
            int n = nodes.Count; if (dist == null || dist.Length != n) { dist = new float[n]; prev = new Edge[n]; } for (int i = 0; i < n; i++) { dist[i] = 1e9f; prev[i] = null; }
            dist[e0.b.id] = 0; open.Clear(); open.Add(e0.b.id); var done = new bool[n];
            while (open.Count > 0)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i; int u = open[bi]; open.RemoveAt(bi); if (done[u]) continue; done[u] = true; if (u == e1.a.id) break;
                foreach (var e in nodes[u].outs) { if (prev[u] != null && e.b == prev[u].a && nodes[u].outs.Count > 1) continue; float nd = dist[u] + e.cost + 2.5f; if (nd < dist[e.b.id]) { dist[e.b.id] = nd; prev[e.b.id] = e; open.Add(e.b.id); } }
            }
            var chain = new List<Edge>(); int c = e1.a.id; float alt = rev1 != null ? dist[rev1.a.id] : 1e9f; if (alt < dist[c]) { c = rev1.a.id; e1 = rev1; }
            for (int guard = 0; guard < 400 && c != e0.b.id && prev[c] != null; guard++) { chain.Add(prev[c]); c = prev[c].a.id; } chain.Reverse();
            void Add(Edge e, float a, float b) { used?.Add(e); res.Add(Along(e, a, out _)); float acc = 0; for (int i = 1; i < e.pts.Length; i++) { acc += Vector3.Distance(e.pts[i - 1], e.pts[i]); if (acc > a + 1 && acc < b - 1) res.Add(e.pts[i]); } res.Add(Along(e, b, out _)); }
            Add(e0, s0, e0.len); foreach (var e in chain) Add(e, 0, e.len); NearestOn(e1, to, out float se); Add(e1, 0, Mathf.Max(1, se)); return res;
        }
        public static Vector3 NearestOn(Edge e, Vector3 p, out float along)
        {
            float bd = 1e9f, acc = 0; along = 0; var on = e.pts[0]; for (int i = 0; i + 1 < e.pts.Length; i++) { var a = e.pts[i]; var d = e.pts[i + 1] - a; float l = d.magnitude; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / (l * l)); var q = a + d * t; float dd = (p - q).sqrMagnitude; if (dd < bd) { bd = dd; on = q; along = acc + t * l; } acc += l; } return on;
        }
        public static string PlaceName(Vector3 p)
        {
            var e = NearestEdge(p, out _, out _); if (e == null) return "Tulsa-ish"; if (e.hwy || e.ramp) return e.name; string x = null; float bd = 1e9f; foreach (var s in streets) if (s.major && s.name != e.name) { bool ns = false; foreach (var t in streets) if (t.name == e.name) ns = t.ns; if (s.ns == ns) continue; float d = Mathf.Abs((s.ns ? p.x : p.z) - s.c); if (d < bd) { bd = d; x = s.name; } }
            return x == null ? e.name : e.name.Replace(" / Route 66", "") + " & " + x.Replace(" / Route 66", "").Replace(" Ave", "").Replace(" St", "").Replace(" Rd", "").Replace(" Dr", "");
        }
    }
}
