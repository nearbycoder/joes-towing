using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JoesTowing
{
    /// Uncle Dub's driving school: nine short lessons in the yard, done with the real truck and the real controls.
    public static class Training
    {
        static Player P => Player.I; static TowTruck T => TowTruck.Cur;
        public const int Lessons = 9; public static bool Quiet; public static bool On => Dispatch.I && Dispatch.I.cur != null && Dispatch.I.cur.id == "training"; static string was; static float wear; static int cones;
        public static Job Make() => new Job { id = "training", title = "Training Day", need = "none", pay = 0, xp = 0, run = Run };
        /// Starts it from anywhere. The player's own truck comes back at the end.
        public static void Begin() { if (Dispatch.I.Busy) Dispatch.I.Cancel(null); Talk.Hush(); Dispatch.I.Accept(Make()); }

        static IEnumerator Run(Job j)
        {
            was = Save.D.truck; Traffic.I.keepOut.Add(new Bounds(new Vector3(236, 0, -36), new Vector3(110, 40, 80))); Game.I.SpawnTruck("truck_regret", new Vector3(244, .1f, -52), 0); wear = T.v.damage; T.v.damage = 0; Traffic.I.ClearAll(); P.Warp(new Vector3(231.5f, .1f, -20), 180); CamRig.I.target = P.transform; CamRig.I.Behind(180); cones = 0; yield return null;
            var dub = Person.all.Find(p => p.id == "dub"); Action talk = null; if (dub) { talk = dub.onTalk; dub.onTalk = null; dub.goal = null; dub.pose = Pose.Wave; dub.transform.position = Ground(new Vector3(235, 0, -36)); dub.Face(P.Pos); dub.look = P.body.head; } else dub = j.Npc("dub", new Vector3(235, 0, -36), 0, Pose.Wave);

            // 1 ---- the mouse
            float turned = 0, y0 = CamRig.I.yaw; Talk.Say("dub: First rule of towin': look around. Most of this job is not hittin' things you already saw."); Coach.Show(1, "LOOK AROUND", () => new (string, string, Func<bool>)[] { (Look, "Look left and right", () => turned > 100) }); j.objective = "Have a look around";
            while (turned < 100) { j.hint = In.touch ? "Drag the right side of the screen" : In.padUsed ? $"Push {In.P("RS")} around" : "Move the mouse"; turned += Mathf.Abs(Mathf.DeltaAngle(y0, CamRig.I.yaw)); y0 = CamRig.I.yaw; yield return null; } yield return Good("dub: Good eyes. You got your mother's neck.");

            // 2 ---- feet
            j.phase = "walk"; Vector3 from = P.Pos; bool ran = false; Coach.Show(2, "WALK", () => new (string, string, Func<bool>)[] { (Move, "Walk", () => U.FlatDist(from, P.Pos) > 4), (Run_, "Hold to run", () => ran), (K(Act.Use), "Talk to Dub", () => j.phase != "walk" && j.phase != "talk") });
            Talk.Say("dub: Now walk on over here. One foot, then the other one."); bool go = false; dub.onTalk = () => go = true; j.phase = "talk"; j.objective = "Walk over to Uncle Dub"; while (!go) { ran |= In.sprint && P.body.speed > 3; j.marker = dub.transform.position; j.hint = U.FlatDist(P.Pos, dub.transform.position) < 3 ? $"Press {K(Act.Use)} to talk" : ""; yield return null; }
            dub.onTalk = null; dub.pose = Pose.Hips; j.marker = null; j.hint = ""; j.phase = ""; Talk.Hush(); yield return Game.I.Scene(dub, "dub: See? Walkin'. They can't even tax it.\njoe: Is this the whole training?\ndub: State of Oklahoma says I gotta teach you nine things. I made up four of 'em.\ndub: Go on. Run to that truck before somebody repossesses it."); Tick();

            // 3 ---- the door
            j.phase = "enter"; ran = false; Coach.Show(3, "GET IN", () => new (string, string, Func<bool>)[] { (Run_, "Hold to run", () => ran || P.InTruck), (K(Act.Enter), "Climb in", () => P.InTruck) }); j.objective = "Get in The Regret"; while (!P.InTruck) { j.hint = $"Walk to the driver's door and press {K(Act.Enter)}"; ran |= In.sprint && P.body.speed > 3; j.marker = T.v.door ? T.v.door.position : T.transform.position; yield return null; } j.marker = null; j.hint = "";
            Tick(); dub.look = null; dub.Go(new Vector3(235.2f, 0, -30), 2.4f, () => { dub.pose = Pose.Hips; dub.look = T ? T.transform : null; });

            // 4 ---- driving
            var gates = new[] { (new Vector3(244.5f, 0, -36), 4f), (new Vector3(250, 0, -20.5f), 60f), (new Vector3(260.5f, 0, -24), 165f) }; var box = new Vector3(260.8f, 0, -45); foreach (var (g, a) in gates) for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { var c = g + Quaternion.Euler(0, a, 0) * new Vector3(s * 2.9f, 0, k * 1.3f); c.y = .07f; Knock.On(j.Prop("cone", c, k * 40, 1, true)); } Pad(j, box, 180, 3.4f, 7.4f, Ui.Yellow);
            int at = 0; bool braked = false; Talk.Say("dub: Door sticks. Everything on her sticks, except what's supposed to.\ndub: Easy on the gas. Go through them cones. BETWEEN 'em, Joe."); Coach.Show(4, "DRIVE", () => new (string, string, Func<bool>)[] { (Gas, "Go", () => at > 0), (Steer, "Steer", () => at > 1), (Hand, "Handbrake", () => braked), (Stop, "Slow down, then stop in the box", () => at > 3) }); var side = P.InTruck;
            while (at < 4)
            {
                j.phase = "gate"; var to = at < 3 ? gates[at].Item1 : box; j.marker = to; j.markerR = at < 3 ? 3 : 2; float d = U.FlatDist(T.v.Pos, to); braked |= In.brake || at > 2; j.objective = at < 3 ? $"Drive between the cones  ({at + 1} of 3)" : "Stop in the yellow box"; j.hint = !P.InTruck ? $"Back in the truck ({K(Act.Enter)})" : at < 3 ? "Follow the marker" : d < 5 ? In.touch ? "Hold BRAKE" : In.padUsed ? $"Hold {In.Stop}" : "Hold S to slow down" : "";
                if (at < 3 ? d < 3.4f : d < 2.8f && Mathf.Abs(T.v.speed) < .6f && P.InTruck) { at++; if (at < 4) { Au.Play("click", .8f); Hud.Toast(at == 1 ? "Easy as pie." : at == 2 ? "Look at you go." : "Now line up with the box.", Ui.Green); } } if (at < 3 && d > 60) { at = 0; T.Reset(new Vector3(244, .3f, -52), 0); Hud.Toast("Dub dragged you back. He charged you nothing. Suspicious.", Ui.Yellow); } yield return null;
            }
            j.phase = ""; j.marker = null; j.hint = ""; yield return Good(cones == 0 ? "dub: Beautiful! I only closed one eye." : cones < 4 ? "dub: That cone had a family, Joe. But you stopped. I'll allow it." : "dub: Son, you hit cones I didn't even put out.");

            // 5, 6 ---- backwards, the hook and the lift
            var c1 = j.Car("sedan", new Vector3(260.8f, .02f, -24.5f), 180, 0, U.Hex("#7fa7a0")); foreach (var p in j.props) if (p && p.TryGetComponent<Knock>(out _) && U.FlatDist(p.transform.position, c1.Pos) < 6) UnityEngine.Object.Destroy(p); Fx.Dust(c1.Pos, 14, 1.6f); Au.At("thud", c1.Pos, .8f); bool lined = false; j.siteP = c1.Pos;
            Talk.Say("dub: Now the real job. Backin' up. Anybody can go forward. Forward is for amateurs.\ndub: Follow the lines on the ground, and back her right into that sedan's nose. Slow."); Coach.Show(5, "BACK IT UP", () => new (string, string, Func<bool>)[] { (Back, "Reverse, nice and slow", () => lined), (Steer, "Aim the tail", () => lined) }); j.objective = "Back up to the sedan"; Load load = new(j, c1, "Back up to the sedan");
            while (!lined) { load.Step(); lined = T.CanHook(out var o, out _) && o == c1 || T.load == c1; yield return null; } Tick(); Talk.Say("dub: That's close enough to smell. Hook it up."); Coach.Show(6, "HOOK AND LIFT", () => new (string, string, Func<bool>)[] { (K(Act.Use), "Hook it", () => T.load == c1), (In.Up_, "Hold to lift it", () => T.load == c1 && T.lift > .85f) }); j.objective = "Hook up the sedan"; bool said = false;
            while (!(T.load == c1 && T.lift >= .85f)) { load.Step(); if (T.load == c1 && !said) { said = true; j.objective = "Lift it off the ground"; Talk.Next("dub: You're a tow truck driver now. It's legally bindin'.\ndub: Now lift. Up, up, up. Like a toddler at a parade."); } yield return null; } yield return Good(null);

            // 7 ---- towing
            var spot = new Vector3(246.5f, 0, -38); Pad(j, spot, 0, 3.6f, 7, Ui.Green); Talk.Say("dub: Take her around to the green spot. Slow in the turns. She swings wide, like your aunt at a wedding."); Coach.Show(7, "TOW IT", () => new (string, string, Func<bool>)[] { (Gas, "Pull away gently", () => !T.load || U.FlatDist(c1.Pos, j.siteP) > 6), (Steer, "Swing around to the green spot", () => U.FlatDist(c1.Pos, spot) < 5), (K(Act.Use), "Stop, then drop it", () => !T.load && U.FlatDist(c1.Pos, spot) < 6.5f) });
            while (true)
            {
                if (T.load != c1 && U.FlatDist(c1.Pos, spot) < 6.5f && c1.rb.linearVelocity.magnitude < .8f) break; if (T.load != c1) { j.objective = "It got away! Hook it back up"; load.Step(); yield return null; continue; }
                j.phase = "deliver"; j.tgt = c1; j.marker = spot; j.markerR = 4; j.objective = "Tow it to the green spot"; j.hint = U.FlatDist(c1.Pos, spot) < 5 ? $"Stop and press {K(Act.Use)} to drop it" : "Get the sedan on the spot, not the truck"; yield return null;
            }
            j.marker = null; j.hint = ""; j.phase = ""; c1.handbrake = true; yield return Good("dub: Set her down gentle. Or however you want to describe that.");

            // 8 ---- the winch
            var sp = Winchable(); var c2 = j.Car("sedan", sp, 0, 90, U.Hex("#b8543f")); Topple(c2, sp); CamRig.I.yaw = Quaternion.LookRotation((sp - P.Pos).Flat()).eulerAngles.y; CamRig.I.pitch = 21; Fx.Dust(c2.Pos, 24, 2.2f); Au.At("crash_big", c2.Pos, .5f); CamRig.Shake(.5f); c2.dead = true; T.v.handbrake = true;
            Talk.Say("tater: Uncle Dub? The other sedan fell over!\ndub: How does a sedan fall over, Tater?\ntater: I was checking under it!\ndub: Perfect. Winch lesson. Joe, hop out and grab the hook off the back of your truck."); bool on() => T.lines.Exists(l => l.load == c2); bool reel = false, near = false; Coach.Show(8, "THE WINCH", () => new (string, string, Func<bool>)[] { (K(Act.Enter), "Get out", () => !P.inCar || c2.Upright), (K(Act.Use), "Grab the hook behind the truck", () => T.Held != null || on() || c2.Upright), (K(Act.Use), "Clip it on the high side of the car", () => on() || c2.Upright), (In.WinchIn, "Hold to reel it in", () => c2.Upright) });
            j.phase = "drag"; j.tgt = c2; float up = 0; while (up < .6f)
            {
                bool h = T.Held != null, a = on(); if (h && !near) { near = true; Talk.Next("dub: Walk it over there and clip it on the high side. High side's where the leverage lives."); } if (a && !reel) { reel = true; Talk.Next("dub: Now stand back and reel her in. Further back. I like you, but I like my insurance more."); }
                j.objective = "Put that sedan back on its wheels"; j.marker = a ? null : h ? c2.Pos : P.inCar ? null : T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear)); j.hint = a ? $"Hold {In.WinchIn}. You can stand anywhere close" : h ? $"Carry the hook to the car and press {K(Act.Use)}" : P.inCar ? $"Press {K(Act.Enter)} to get out" : $"Go to the back of the truck and press {K(Act.Use)}"; up = c2.Upright && c2.rb.linearVelocity.magnitude < 1.5f ? up + Time.deltaTime : 0; if (c2.Pos.y < -5) Topple(c2, Winchable()); yield return null;
            }
            j.phase = ""; j.marker = null; j.hint = ""; foreach (var l in T.lines) if (l.load == c2 || l.held) T.Detach(l); yield return Good("dub: HA! Back on her feet! Forty years, and that still gets me."); j.objective = "Nice work"; yield return Talk.Run("dub: Last thing is the phone. That's where the work comes from. Also the government.");
            if (talk != null && dub) { dub.onTalk = talk; dub.pose = Pose.Hips; }
        }

        /// What happens when the lessons are over, or the player has had enough of them.
        public static void After(bool finished)
        {
            Coach.Hide(); bool first = !Save.Flag("trained"); if (finished) { Au.Play("levelup"); Hud.Banner("LICENSED (ISH)", "TRAINING COMPLETE"); if (first) { Save.D.money += 40; Hud.Toast("+$40 from Uncle Dub. \"Don't tell Darlene.\"", Ui.Green); } } Save.Set("trained"); bool ride = P.InTruck; var at = T.transform.position; float yaw = T.transform.eulerAngles.y; T.v.damage = wear;
            if (was != null && was != Save.D.truck) { Game.I.SpawnTruck(was, new Vector3(236, .1f, -26), 0); if (ride) P.Enter(T.v, true); } was = null; Game.I.YardPeople(); Save.Write(); if (Quiet) return; Dispatch.I.Fill(true); if (Save.D.story == 0) Game.I.StartCoroutine(finished ? Phone() : Straight()); else Dispatch.I.Ring(8);
        }
        static IEnumerator Straight() { yield return null; var o = Dispatch.I.offers.Find(x => x.id == "first"); if (o != null) Dispatch.I.Accept(o); }
        /// 9 ---- the job board, and the first real call on it.
        static IEnumerator Phone()
        {
            Talk.Say("dub: Open your phone and take the gold call. The gold ones move things along.\ndub: And Joe? Drive like your mother's watchin'. She is. She bought a scanner."); bool open = false; Coach.Show(9, "THE PHONE", () => new (string, string, Func<bool>)[] { (K(Act.Phone), "Open the job board", () => open), (In.touch ? "TAP" : In.padUsed ? In.P("A") : "CLICK", "Press TAKE IT on the gold call", () => Dispatch.I.Busy) }); while (!Dispatch.I.Busy && Game.I.playing) { open |= Menu.I.tab == "jobs"; yield return null; } if (Game.I.playing) Tick(); Coach.Hide();
        }

        // ------------------------------------------------------------------ bits
        class Load { readonly Job j; readonly Vehicle v; public Load(Job a, Vehicle b, string o) { j = a; v = b; } public void Step() { if (T.load == v) { j.phase = "raise"; j.hint = $"Hold {In.Up_} to lift it off the ground"; j.marker = null; return; } j.phase = "load"; j.tgt = v; j.hint = j.Hint(v); if (j.hint.StartsWith("Swing") && Vector3.Dot(T.transform.forward, v.Pos - T.v.Pos) < 0) j.hint = $"It's right behind you. Hold {Back}"; j.marker = v.Pos; } }
        static string K(Act a) => In.Key(a); static string Move => In.Walk; static string Look => In.Look_; static string Run_ => In.Run; static string Gas => In.Gas; static string Steer => In.Steer; static string Back => In.Stop; static string Stop => In.Stop; static string Hand => In.Hand;
        static Vector3 Ground(Vector3 p) { p.y = Person.Floor(p + Vector3.up); return p; }
        static void Tick() { Au.Play("success", .7f); }
        static IEnumerator Good(string line) { Tick(); yield return null; if (line != null) { Talk.Next(line); for (float t = 0; t < 9 && Talk.I.Speaking; t += Time.deltaTime) yield return null; } else if (!Talk.fast) yield return new WaitForSeconds(.6f); }
        /// On its side with the wheels toward the truck, so the cable goes over the top.
        static void Topple(Vehicle c, Vector3 p) { var away = (p - T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear))).Flat().normalized; var q = Quaternion.LookRotation(Vector3.Cross(Vector3.up, away), away); c.Teleport(p + Vector3.up * (c.half.x + .14f) - away * c.center.y, q); }
        /// Somewhere open behind or beside the truck, with room to fall over.
        static Vector3 Winchable() { var q = Quaternion.Euler(0, T.transform.eulerAngles.y, 0); var tail = T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear)); Vector3 best = new(258, .02f, -36); float bs = -1e9f; for (int i = 0; i < 40; i++) { var p = tail + q * Quaternion.Euler(0, 95 + i % 10 * 18.5f, 0) * Vector3.forward * (8 + i / 10 * 1.5f); p.y = .02f; if (p.x < 240 || p.x > 266 || p.z < -62 || p.z > -16) continue; float s = -Mathf.Abs(U.FlatDist(p, tail) - 9.5f) - U.FlatDist(p, new Vector3(253, 0, -38)) * .1f; if (Physics.CheckSphere(p + Vector3.up * 2.4f, 2.2f, 1 << Lay.World | 1 << Lay.Vehicle | 1 << Lay.Prop)) s -= 20; if (U.FlatDist(p, P.Pos) < 5) s -= 9; if (s > bs) { bs = s; best = p; } } return best; }
        /// A painted parking box.
        static void Pad(Job j, Vector3 c, float yaw, float w, float l, Color col)
        {
            var mb = new MB(); var m = new Mt("#ffffff"); w /= 2; l /= 2; const float b = .22f; mb.Rect(-w, -l, -w + b, l, 0, m); mb.Rect(w - b, -l, w, l, 0, m); mb.Rect(-w, -l, w, -l + b, 0, m); mb.Rect(-w, l - b, w, l, 0, m); for (float z = -l + 1; z < l - 1; z += 1.5f) mb.Quad(new Vector3(-w + .3f, 0, z), new Vector3(-w + .3f, 0, z + .35f), new Vector3(w - .3f, 0, z + 1.1f), new Vector3(w - .3f, 0, z + .75f), m);
            var g = new GameObject("pad"); g.transform.SetPositionAndRotation(c + Vector3.up * .09f, Quaternion.Euler(0, yaw, 0)); g.AddComponent<MeshFilter>().sharedMesh = mb.Build(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Hud.Flat(new Color(col.r, col.g, col.b, .5f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; j.props.Add(g);
        }
        class Knock : MonoBehaviour { bool hit; public static void On(GameObject g) => g.AddComponent<Knock>(); void OnCollisionEnter(Collision c) { if (hit || !c.rigidbody || c.relativeVelocity.magnitude < 1.2f || !c.rigidbody.GetComponent<Vehicle>()) return; hit = true; cones++; Au.At("boing", transform.position, .5f); } }
    }

    /// The card in the corner that says which keys to press and ticks them off.
    public static class Coach
    {
        static GameObject card; static readonly List<(Image box, Text tick, Text what, Func<bool> ok, bool[] done)> rows = new(); static readonly List<(Image cap, Text t, string key)> caps = new(); public static bool On => card;
        static int mode, num; static string head; static Func<(string, string, Func<bool>)[]> make; public static void Hide() { make = null; Clear(); }
        static void Clear() { if (card) UnityEngine.Object.Destroy(card); card = null; rows.Clear(); caps.Clear(); }
        public static void Show(int n, string title, Func<(string, string, Func<bool>)[]> rowsOf)
        {
            Clear(); if (!Hud.I) return; num = n; head = title; make = rowsOf; mode = In.Mode; var r = rowsOf(); float w = 430, h = 118 + r.Length * 50; var c = Ui.Img(Hud.Panel, Ui.Panel, Ui.Round).rectTransform.At(0, 1, In.touch ? 282 : Application.isMobilePlatform ? 44 : 26, -122, w, h); card = c.gameObject; var bar = Ui.Img(c, Ui.Yellow, Ui.Round); bar.rectTransform.At(0, 1, 0, 0, w, 36); Ui.Txt(bar.transform, "TRAINING DAY", 20, Ui.Ink, Lib.fat).rectTransform.Fill(18); Ui.Txt(bar.transform, $"{n} / {Training.Lessons}", 20, Ui.Ink, Lib.fat, TextAnchor.MiddleRight).rectTransform.Fill(0, 0, 18);
            Ui.Txt(c, title, 32, Ui.Cream, Lib.fat).rectTransform.At(0, 1, 18, -42, w - 36, 40); float y = -90; foreach (var (k, what, ok) in r) { float x = Caps(c, k, 18, y, 38, caps); x = Mathf.Max(x, 92); var t = Ui.Txt(c, what, 21, Ui.Cream, Lib.bold); t.rectTransform.At(0, 1, x + 6, y, w - x - 58, 38); t.resizeTextForBestFit = true; t.resizeTextMaxSize = 21; t.resizeTextMinSize = 14; var b = Ui.Img(c, new Color(1, 1, 1, .10f), Ui.Circle); b.rectTransform.At(1, 1, -16, y - 5, 28, 28); var tk = Ui.Txt(b.transform, "", 20, Ui.Ink, Lib.fat, TextAnchor.MiddleCenter); tk.rectTransform.Fill(); rows.Add((b, tk, t, ok, new bool[1])); y -= 50; }
            Ui.Txt(c, In.touch ? "Tap  II  to skip training" : In.padUsed ? In.P("MENU") + "  to skip training" : "ESC to skip training", 15, Ui.Dim, Lib.slim, TextAnchor.LowerLeft).rectTransform.At(0, 0, 18, 7, 300, 20); for (int i = 0; i < Training.Lessons; i++) Ui.Img(c, i < n - 1 ? Ui.Green : i == n - 1 ? Ui.Yellow : new Color(1, 1, 1, .16f), Ui.Circle).rectTransform.At(1, 0, -18 - (Training.Lessons - 1 - i) * 13, 11, 9, 9);
        }
        /// Draws keyboard keys. "W A S D" is four of them, "D-PAD UP" is one. Returns where the next thing can go.
        public static float Caps(Transform p, string keys, float x, float y, float h, List<(Image, Text, string)> list = null)
        {
            if (Pad(keys)) { var g = Ui.Txt(p, keys, (int)(h * (h > 30 ? .92f : 1)), Ui.Cream, Lib.bold, TextAnchor.MiddleCenter); g.horizontalOverflow = HorizontalWrapMode.Overflow; float gw = g.preferredWidth; g.rectTransform.At(0, 1, x, y, gw, h); g.rectTransform.pivot = new Vector2(.5f, .5f); g.rectTransform.anchoredPosition += new Vector2(gw / 2, -h / 2); list?.Add((null, g, keys)); return x + gw + 8; }
            foreach (var k in keys is "W A S D" or "A D" or "W S" or "R V" or "G B" ? keys.Split(' ') : new[] { keys }) { float w = k.Length == 1 ? h : Mathf.Max(h, 18 + k.Length * h * .30f); var sh = Ui.Img(p, new Color(.55f, .52f, .45f, 1), Ui.Round); sh.pixelsPerUnitMultiplier = 2.4f; sh.rectTransform.At(0, 1, x, y, w, h); var f = Ui.Img(sh.transform, Ui.Cream, Ui.Round); f.pixelsPerUnitMultiplier = 2.4f; f.rectTransform.Fill(0, h * .13f); var t = Ui.Txt(f.transform, k, (int)(h * (k.Length > 2 ? .44f : .58f)), Ui.Ink, Lib.fat, TextAnchor.MiddleCenter); t.rectTransform.Fill(3, 0, 3); list?.Add((f, t, k)); x += w + 5; } return x + 5;
        }
        static bool Pad(string s) { foreach (char c in s) if (In.IsIcon(c)) return true; return false; }
        public static bool Lit(string k) => k switch { "W" => In.move.y > .1f, "S" => In.move.y < -.1f, "A" => In.move.x < -.1f, "D" => In.move.x > .1f, "SHIFT" => In.sprint, "SPACE" => In.brake, "E" => In.Held(Act.Use), "F" => In.Held(Act.Enter), "R" => In.lever > 0, "V" => In.lever < 0, "G" => In.winch > 0, "B" => In.winch < 0, "MOUSE" => In.look.sqrMagnitude > .05f, "LEFT STICK" => In.move.sqrMagnitude > .1f, "H" => In.horn, _ => false };
        public static void Light(List<(Image cap, Text t, string key)> l) { foreach (var (c, g, k) in l) if (!c && g) { bool lit = false; foreach (char q in k) lit |= In.Lit(q); g.transform.localScale = Vector3.one * U.Damp(g.transform.localScale.x, lit ? 1.28f : 1, 20, Time.unscaledDeltaTime); } else if (c) { bool on = Lit(k); c.color = on ? Ui.Yellow : Ui.Cream; c.rectTransform.offsetMin = new Vector2(0, on ? 1 : c.rectTransform.rect.height > 0 ? ((RectTransform)c.transform.parent).rect.height * .13f : 4); c.rectTransform.offsetMax = new Vector2(0, on ? -3 : 0); } }
        public static void Update()
        {
            if (!card) return; if (!Training.On && !Game.I.playing) { Hide(); return; } if (mode != In.Mode && make != null) { var was = rows.ConvertAll(x => x.done[0]); Show(num, head, make); for (int i = 0; i < rows.Count && i < was.Count; i++) if (was[i]) { var (b, tk, t, _, done) = rows[i]; done[0] = true; b.color = Ui.Green; tk.text = "✓"; t.color = Ui.Green; } } Light(caps); foreach (var (b, tk, t, ok, done) in rows) { if (!done[0] && ok()) { done[0] = true; b.color = Ui.Green; tk.text = "✓"; t.color = Ui.Green; b.transform.localScale = Vector3.one * 1.7f; Au.Play("click", .5f); } b.transform.localScale = Vector3.one * U.Damp(b.transform.localScale.x, 1, 9, Time.unscaledDeltaTime); }
        }
    }

    /// The little list of keys that fit what Joe is doing right now, and how-to cards the first time something new turns up.
    public static class Hints
    {
        static RectTransform box; static string shown; static readonly List<(Image, Text, string)> caps = new(); static float ask, t;
        public static bool On => Save.D.keys == 1 || Save.D.keys < 0 && Save.D.jobs < 8;
        static string What()
        {
            var P = Player.I; var T = TowTruck.Cur; if (In.touch || !On || Coach.On || !T) return ""; string s = ""; void A(string k, string w) => s += k + "\t" + w + "\n"; string K(Act a) => In.Key(a); bool pad = In.padUsed, cable = T.lines.Exists(l => l.Attached), near = U.FlatDist(P.Pos, T.transform.position) < 16; string UD = pad ? In.P("UD") : "R V", WG = pad ? In.P("RB") + " " + In.P("LB") : "G B";
            void Boom() { if (pad) { if (!In.CanBoom) return; if (!In.boom) { A(In.P("LEFT"), "Move the boom"); return; } A(In.P("RS"), "Aim the boom"); if (T.def.crane) A(In.P("UD"), "Longer / shorter"); A(In.P("LEFT"), "Done with the boom"); } else if (T.def.crane) { A("ARROWS", "Aim the boom"); A("[ ]", "Longer / shorter"); } }
            if (P.inCar)
            {
                bool slow = Mathf.Abs(P.inCar.speed) < 4; if (pad) A(In.Gas + " " + In.Stop, "Go / stop, reverse"); else A("W S", "Go / stop, reverse"); A(In.Steer, "Steer"); A(In.Hand, "Handbrake"); if (P.InTruck && T.def.rig != Rig.Trailer && (slow || T.load && T.lift < .5f) && !(In.boom && T.def.crane)) A(UD, T.def.rig == Rig.Lift ? "Lift up / down" : "Bed level / tilt"); else if (P.InTruck && slow && T.def.rig == Rig.Trailer) A(UD, "Ramps up / down"); if (P.InTruck && cable) A(WG, "Winch in / out");
                if (P.InTruck && slow) Boom(); A(K(Act.Horn), "Horn"); if (!pad || !(slow && T.lines.Count > 1)) A(pad ? In.P("RIGHT") : "J", "Flashing lights"); if (pad && !(slow && In.CanBoom)) A(In.P("LEFT"), "Radio"); if (slow) A(K(Act.Enter), "Get out"); A(K(Act.Phone), "Phone");
            }
            else { A(In.Walk, "Walk"); A(In.Run, "Run"); if (!In.touch) A(pad ? In.P("X") : "SPACE", "Jump"); if (near && cable) A(WG, "Winch in / out"); if (cable && T.lines.Count > 1) A(K(Act.Line), "Switch cable"); if (near && T.def.rig == Rig.Deck) A(UD, "Bed level / tilt"); if (near) Boom(); A(K(Act.Phone), "Phone"); }
            return s;
        }
        public static void Update()
        {
            if ((ask -= Time.unscaledDeltaTime) < 0 || !box) { ask = .12f; string w = What(); if (w != shown || !box) { shown = w; if (box) UnityEngine.Object.Destroy(box.gameObject); caps.Clear(); box = Ui.Box(Hud.Panel, "keys").At(0, 0, Application.isMobilePlatform ? 44 : 26, 288, 300, 300); if (w.Length > 0) Ui.Img(box, new Color(.05f, .07f, .1f, .55f), Ui.Round).rectTransform.At(0, 0, -10, -8, 236, (w.Split('\n').Length - 1) * 31 + 22); var l = w.Split('\n'); float y = -300 + (l.Length - 1) * 31; foreach (var r in l) { int i = r.IndexOf('\t'); if (i < 1) continue; float x = Coach.Caps(box, r.Substring(0, i), 0, y, 25, caps); Ui.Txt(box, r.Substring(i + 1), 18, Ui.Cream, Lib.bold, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, x, y, 220, 25); y -= 31; } } }
            Coach.Light(caps); if ((t -= Time.deltaTime) < 0) { t = 1; Cards(); }
        }
        /// Something new just happened: explain it once.
        static void Cards()
        {
            var T = TowTruck.Cur; var P = Player.I; if (!T || Coach.On || Hud.Tipping || Talk.fast) return; var d = T.def; var j = Dispatch.I.cur; string K(Act a) => In.Key(a);
            if (P.InTruck && d.rig == Rig.Deck && j != null && j.phase == "load") Hud.Tip("deck", $"THE ROLLBACK\n1. Park with your tail to the car.\n2. Hold <b>{In.Down_}</b> to slide and tilt the bed.\n3. Get out, hook the cable to the bumper.\n4. Hold <b>{In.WinchIn}</b> to pull it aboard.\n5. Press <b>{K(Act.Use)}</b> to strap it, hold <b>{In.Up_}</b> to level.");
            else if (T.lines.Count > 1 && j != null && j.phase == "drag") Hud.Tip("two", $"TWO CABLES\nThis truck has a left and a right winch. Hook both to the high side of the wreck, then press <b>{K(Act.Line)}</b> until it says <b>Both cables</b> and hold <b>{In.WinchIn}</b>.");
            else if (T.load && T.lift > .8f && Save.D.jobs > 0) Hud.Tip("chains", $"SAFETY CHAINS\nGet out and walk back to the wheel lift. Hold <b>{K(Act.Use)}</b> to add chains and lights. It takes a second, the load can't bounce off, and people tip for it.");
            else if (T.v.damage > .35f) Hud.Tip("repair", $"DENTS\nThe truck gets slower as it gets uglier. Open the phone (<b>{K(Act.Phone)}</b>), tab <b>TRUCKS</b>, and fix it.");
            else if (j == null && Fleet.All.Exists(f => f.price > 0 && f.price <= Save.D.money && f.level <= Save.Level && Save.Truck(f.id) == null)) Hud.Tip("buy", $"NEW TRUCK\nYou can afford a better truck. Phone (<b>{K(Act.Phone)}</b>), tab <b>TRUCKS</b>. Bigger trucks take bigger jobs, and bigger jobs pay a LOT more.");
            else if (j == null && Save.D.trucks.Count > 1 && Save.D.crew.Count == 0) Hud.Tip("crew", $"HIRING\nYou own a spare truck. Phone (<b>{K(Act.Phone)}</b>), tab <b>CREW</b>: put somebody in it and they earn money while you work. Mostly.");
            else if (j == null && Save.D.jobs == 1) Hud.Tip("next", $"GETTING PAID\nPress <b>{K(Act.Phone)}</b> for the job board. Any job pays, but the <color=#ffc933>gold</color> ones move the story along. Green text means your truck can do it.");
            else if (j != null && j.smooth > 0 && T.Hauling) Hud.Tip("smooth", "FRAGILE\nWatch the bar at the top. Brake early and turn slowly. Every bounce takes a bite out of your pay.");
        }
    }

    /// Lines on the ground behind the truck: where the tail will go with the wheel turned like this.
    public class BackGuide : MonoBehaviour
    {
        Mesh m; Material mat; MeshRenderer r; readonly List<Vector3> v = new(); readonly List<int> t = new(); Transform dot;
        public static void Make() { var g = new GameObject("back guide"); g.AddComponent<BackGuide>(); }
        void Awake() { m = new Mesh(); m.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh = m; r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat = Hud.Flat(Color.white); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; }
        void LateUpdate()
        {
            var T = TowTruck.Cur; Vehicle o = null; Vector3 d = default; bool on = T && Game.I.playing && !Game.I.cinema && Player.I.InTruck && T.def.rig != Rig.Trailer && !T.Hauling && T.v.speed < 1.5f && Hud.Shown; if (on) { o = T.Near(out _, out d, 13); on = o && !o.kinematicAI && (Dispatch.I.cur == null || Dispatch.I.cur.cars.Contains(o)); } r.enabled = on; if (!on) return;
            bool good = Mathf.Abs(d.x) < .7f + T.def.cls * .08f, hook = T.CanHook(out _, out _); mat.SetColor("_Color", hook ? new Color(.2f, 1.9f, .5f, .85f) : good ? new Color(.35f, 1.3f, .45f, .62f) : new Color(1.9f, 1.2f, .1f, .62f)); float zr = 0; int n = 0; foreach (var w in T.v.wheels) if (!w.front && !w.leg) { zr += w.pos.z; n++; } zr /= Mathf.Max(1, n); float zf = 0; foreach (var w in T.v.wheels) if (w.front) zf = w.pos.z; var h = T.transform.InverseTransformPoint(T.HitchPos); float zh = T.def.rig == Rig.Deck ? T.v.Rear : h.z; float len = Mathf.Clamp(-d.z, .6f, 9), k = Mathf.Tan(T.v.steerAng * Mathf.Deg2Rad) / Mathf.Max(1, zf - zr), wd = T.def.rig == Rig.Deck ? 1.05f : .8f;
            v.Clear(); t.Clear(); Vector3 At(float x, float s) { var p = new Vector3(x, 0, zh); if (Mathf.Abs(k) < 1e-3f) p.z -= s; else { float R = 1 / k, a = s * k; var q = p - new Vector3(R, 0, zr); float c = Mathf.Cos(a), si = Mathf.Sin(a); p = new Vector3(R, 0, zr) + new Vector3(q.x * c - q.z * si, 0, q.z * c + q.x * si); } var g = T.transform.TransformPoint(p); g.y = Physics.Raycast(new Vector3(g.x, T.transform.position.y + 1.4f, g.z), Vector3.down, out var hit, 4, 1 << Lay.World) ? hit.point.y + .07f : T.transform.position.y + .07f; return g; }
            void Strip(float x0, float x1, float a, float b) { const int S = 8; int i0 = v.Count; for (int i = 0; i <= S; i++) { float s = Mathf.Lerp(a, b, i / (float)S); v.Add(At(x0, s)); v.Add(At(x1, s)); if (i > 0) { int q = i0 + i * 2; t.Add(q - 2); t.Add(q - 1); t.Add(q); t.Add(q); t.Add(q - 1); t.Add(q + 1); t.Add(q - 2); t.Add(q); t.Add(q - 1); t.Add(q); t.Add(q + 1); t.Add(q - 1); } } }
            Strip(-wd - .07f, -wd + .07f, 0, len); Strip(wd - .07f, wd + .07f, 0, len); for (float s = len; s > .3f; s -= 1.6f) Strip(-wd, wd, s - .06f, s + .06f); m.Clear(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
        }
    }
}
