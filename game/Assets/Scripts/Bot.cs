using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Headless play-tester. Runs only in -batchmode builds: ./dev.sh -test name
    [DefaultExecutionOrder(5000)] public class Bot : MonoBehaviour
    {
        static Bot I; public static bool on => I; RenderTexture rt; static string dir; string test = "shots"; int n; public static void Prepare() { I = Game.I.gameObject.AddComponent<Bot>(); dir = Environment.GetEnvironmentVariable("SHOTS") ?? "."; I.rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; CamRig.Cam.targetTexture = I.rt; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-test"); if (i >= 0 && i + 1 < a.Length) I.test = a[i + 1]; }
        public static void Go() => I.StartCoroutine(I.Run());
        static float filmT; string want; public IEnumerator Shot(string n) { want = n; while (want != null) yield return null; } public Action onLate; void LateUpdate() { onLate?.Invoke(); Film(); if (want != null) { Snap(want); want = null; } }
        void Snap(string name) { CamRig.Cam.Render(); RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); System.IO.File.WriteAllBytes(dir + "/" + name + ".png", t.EncodeToPNG()); Destroy(t); }
        public static void Log(string s) => Debug.Log("INFO " + s);
        IEnumerator Run() { yield return null; foreach (var t in test.Split(',')) switch (t) { case "shots": yield return City(); break; case "ui": yield return UiShots(); break; case "play": yield return Autopilot.All(this); break; case "drive": yield return Autopilot.Roads(this); break; case "cabs": yield return Cabs(); break; case "press": yield return Press(); break; case "fleet": yield return FleetPics(); break; case "bench": yield return Bench.Frames(this); break; case "winch": yield return Bench.Winch(this); break; case "wall": yield return Autopilot.Wall(); break; case "school": yield return Autopilot.School(this); break; case "hitch": yield return Bench.Hitch(this); break; } Application.Quit(); }
        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        static readonly (string n, float x, float y, float z, float yaw, float pitch, float h, Wx w)[] S = {
            ("yard", 232, 2.4f, 6, 180, 4, 9, Wx.Clear), ("street", 296, 2.2f, 2, 90, 3, 16.5f, Wx.Clear), ("downtown", -90, 3, 0, 270, -6, 10, Wx.Clear), ("aerial", 300, 160, -700, 0, 24, 14, Wx.Clear), ("hwy", 700, 10, 455, 90, 4, 17.8f, Wx.Clear), ("ramp", 160, 6, 520, 220, 10, 12, Wx.Clear), ("driller", 944, 2.4f, -290, 180, -12, 11, Wx.Clear), ("nightrain", 330, 2.2f, 2, 90, 2, 22, Wx.Rain), ("dtnight", 60, 5, 2, 270, -8, 21, Wx.Clear), ("whale", 2290, 3, 60, 0, 5, 9, Wx.Clear), ("snow", 460, 2.4f, -300, 90, 2, 10, Wx.Snow), ("river", -200, 14, -300, 270, 14, 18.4f, Wx.Cloudy), ("top", 600, 900, -300, 0, 90, 12, Wx.Clear), ("suburb", 750, 3, -760, 40, 3, 15, Wx.Clear), ("main", 392, 2.2f, -4, 78, 2, 16, Wx.Clear), ("mainnight", 392, 2.2f, -4, 78, 2, 21, Wx.Clear), ("lot", 900, 6, -140, 215, 12, 11, Wx.Clear), ("roof", 520, 38, 90, 130, 20, 17, Wx.Clear), ("lane", 670, 2.4f, -675, 90, 4, 14, Wx.Clear), ("dt2", -230, 2.2f, 148, 100, -6, 12, Wx.Clear), ("yardair", 260, 30, 70, 205, 24, 10, Wx.Clear), ("tree", 750, 2.2f, -745, 60, -4, 15, Wx.Clear), ("park", 150, 2.4f, -420, 40, 0, 10, Wx.Clear), ("industry", 500, 14, 520, 60, 10, 13, Wx.Clear) };
        /// Clean pictures of every truck for the website.
        IEnumerator FleetPics() { Sky.I.Set(Wx.Clear, true); Sky.I.hour = 10; yield return Frames(30); foreach (var d in Fleet.All) { Photo.Forget(d.id); var t = (Texture2D)Photo.Of(d, null); yield return Frames(8); System.IO.File.WriteAllBytes(dir + "/fleet_" + d.id + ".png", t.EncodeToPNG()); } }
        IEnumerator City()
        {
            Log($"spots {World.I.spots.Count} lamps {World.I.lampPts.Count} built in {Time.realtimeSinceStartup:0.0}s");
            var only = Environment.GetEnvironmentVariable("ONLY"); Ui.Root.enabled = false; Game.I.playing = false; foreach (var s in S)
            {
                if (only != null && Array.IndexOf(only.Split(','), s.n) < 0) continue; Player.I.Warp(new Vector3(s.x, .3f, s.z - 3), 0); Player.I.body.gameObject.SetActive(false); CamRig.I.fixedPos = new Vector3(s.x, s.y, s.z); CamRig.I.fixedLook = CamRig.I.fixedPos.Value + Quaternion.Euler(s.pitch, s.yaw, 0) * Vector3.forward * 20; CamRig.I.snap = true; Sky.I.frozen = true; Sky.I.hour = s.h; Sky.I.Set(s.w, true); World.I.focus = CamRig.I.fixedPos.Value; yield return Frames(24); yield return Shot(s.n); Debug.Log($"INFO {s.n} drawn={World.I.drawn} tris={World.I.tris / 1000}k");
            }
            Player.I.body.gameObject.SetActive(true); Ui.Root.enabled = true;
        }
        /// Joe behind the wheel of every truck, from the front and the side.
        IEnumerator Cabs()
        {
            Ui.Root.enabled = false; Game.I.playing = true; Sky.I.frozen = true; Sky.I.hour = 11; Sky.I.Set(Wx.Clear, true); foreach (var d in Fleet.All)
            {
                if (!Save.D.trucks.Exists(t => t.id == d.id)) Save.D.trucks.Add(new OwnedTruck { id = d.id }); Game.I.SpawnTruck(d.id, new Vector3(236, .3f, -30), 0); Player.I.Enter(TowTruck.Cur.v, true); yield return new WaitForSeconds(2); yield return null; var v = TowTruck.Cur.v; var e = Player.I.body.head.position; Log($"{d.id} head {v.transform.InverseTransformPoint(e).y:0.00} roof {v.center.y + v.half.y:0.00} scale {Player.I.transform.localScale.x:0.00}");
                foreach (var (n, o, f) in new[] { ("a", new Vector3(-2.6f, .35f, 2.6f), 34f), ("b", new Vector3(-3.4f, .1f, -.1f), 34f), ("c", new Vector3(-9, 3, 9), 40f) }) { CamRig.I.fixedPos = v.transform.TransformPoint(v.transform.InverseTransformPoint(e) + o); CamRig.I.fixedLook = e; CamRig.I.zoom = 50 / f; CamRig.I.snap = true; yield return Frames(30); yield return Shot($"cab_{d.id}_{n}"); }
            }
            CamRig.I.zoom = 1; CamRig.I.fixedPos = null; Ui.Root.enabled = true;
        }
        /// Posed pictures for the website: ./dev.sh -test press
        IEnumerator Press()
        {
            Ui.Root.enabled = false; Game.I.playing = true; Sky.I.frozen = true; Talk.fast = true; Save.D.christmas = false; foreach (var d in Fleet.All) if (Save.Truck(d.id) == null) Save.D.trucks.Add(new OwnedTruck { id = d.id });
            IEnumerator Snap(string n, Vector3 p, Vector3 look, float fov, float hour, Wx w) { Sky.I.hour = hour; Sky.I.Set(w, true); World.I.focus = look; CamRig.I.fixedPos = p; CamRig.I.fixedLook = look; CamRig.I.zoom = 50 / fov; CamRig.I.snap = true; yield return Frames(70); yield return Shot("press_" + n); }
            var only = Environment.GetEnvironmentVariable("ONLY"); bool Do(string n) => only == null || Array.IndexOf(only.Split(','), n) >= 0; var P = Player.I;
            if (Do("hero"))
            {   // Joe and Big Red out front of the shop, end of the day
                Game.I.SpawnTruck("truck_heavy", new Vector3(238, .3f, -22), 40); yield return new WaitForSeconds(1); P.Exit(true); P.Warp(new Vector3(239.2f, .1f, -14.2f), 35); P.body.pose = Pose.Hips; TowTruck.Cur.v.strobe = true; TowTruck.Cur.v.head = true; yield return Snap("hero", new Vector3(242.0f, 1.2f, -10.4f), new Vector3(236.6f, 2.0f, -20), 50, 16.7f, Wx.Clear); yield return Snap("face", new Vector3(240.6f, 1.75f, -11.9f), new Vector3(239.0f, 1.62f, -14.6f), 38, 16.4f, Wx.Clear);
            }
            if (Do("crew")) { string[] who = { "tater", "darlene", "rhonda", "dub", "pickle", "gary" }; P.Exit(true); P.Warp(new Vector3(228, .1f, -30), 0); P.body.pose = Pose.Hips; var l = new List<Person>(); for (int i = 0; i < who.Length; i++) { float x = i < 3 ? -3.3f + i * 1.1f : 1.1f + (i - 3) * 1.1f; var q = Person.Spawn(who[i], new Vector3(228 + x, .05f, -30 - Mathf.Abs(x) * .22f), x * -5); q.pose = new[] { Pose.Cheer, Pose.Phone, Pose.Hips, Pose.Point, Pose.Stand, Pose.Wave }[i]; l.Add(q); } var b = Critter.Spawn("dog", new Vector3(229, .05f, -28.7f)); yield return Snap("crew", new Vector3(228, 1.4f, -23.8f), new Vector3(228, 1.3f, -30), 50, 16.8f, Wx.Clear); foreach (var q in l) Destroy(q.gameObject); }
            if (Do("wiener")) { Game.I.SpawnTruck("truck_rollback", new Vector3(560, .3f, -4), 90); yield return null; var T = TowTruck.Cur; var c = Vehicle.Spawn("wiener", T.transform.position, 90); c.rb.isKinematic = true; c.rb.detectCollisions = false; c.frozen = true; c.transform.SetParent(T.transform); c.transform.localPosition = new Vector3(0, 1.17f, -2.75f); c.transform.localRotation = Quaternion.identity; P.Enter(T.v, true); T.v.strobe = true; yield return new WaitForSeconds(1.5f); yield return Snap("wiener", new Vector3(567.5f, 1.5f, -.6f), new Vector3(556.5f, 2.1f, -4.6f), 52, 16.9f, Wx.Clear); Destroy(c.gameObject); }
            if (Do("roll")) { var c = Vehicle.Spawn(Cars.All["tanker"], new Vector3(800, 8.6f, 445), Quaternion.Euler(0, 84, 90)); for (int i = 0; i < 26; i++) { var b = Vehicle.all.Count; var g = new GameObject("crate") { layer = Lay.Prop }; g.transform.SetPositionAndRotation(new Vector3(790 + UnityEngine.Random.Range(-9f, 9), 7.3f, 446 + UnityEngine.Random.Range(-5f, 3)), Quaternion.Euler(0, i * 40, 0)); g.AddComponent<MeshFilter>().sharedMesh = Lib.PropMesh(i % 3 == 0 ? "barrel" : "cone"); g.AddComponent<MeshRenderer>().sharedMaterial = Lib.world; } Game.I.SpawnTruck("truck_heavy", new Vector3(786, 7.4f, 443), 262); P.Exit(true); P.Warp(new Vector3(789.5f, 7.1f, 439.8f), 250); P.body.pose = Pose.Hips; TowTruck.Cur.v.strobe = true; Person.Spawn("pickle", new Vector3(787.5f, 7.05f, 439.2f), 235).pose = Pose.Shake; yield return new WaitForSeconds(2); yield return Snap("roll", new Vector3(787, 9.4f, 431.5f), new Vector3(794, 8.0f, 445), 58, 17.2f, Wx.Clear); }
            if (Do("night")) { Game.I.SpawnTruck("truck_medium", new Vector3(404, .3f, -5), 90); yield return null; P.Enter(TowTruck.Cur.v, true); TowTruck.Cur.v.strobe = true; TowTruck.Cur.v.head = true; yield return new WaitForSeconds(1.5f); yield return Snap("night", new Vector3(413.5f, 1.5f, -1.6f), new Vector3(400, 2.6f, -5.6f), 54, 21.2f, Wx.Rain); }
            if (Do("driller")) { Game.I.SpawnTruck("truck_rotator", new Vector3(950, .3f, -314), 75); yield return new WaitForSeconds(1); P.Exit(true); P.Warp(new Vector3(955.6f, .1f, -305), 60); P.body.pose = Pose.Point; yield return Snap("driller", new Vector3(959, 1.2f, -300), new Vector3(946, 11f, -330), 66, 15.6f, Wx.Clear); }
            CamRig.I.zoom = 1; CamRig.I.fixedPos = null; Ui.Root.enabled = true;
        }
        /// Frames for the trailer. FILM=dir makes the autopilot keep the camera on and save every frame.
        public static string film; int frame; float orbit = 40, cutT; Vector3 fMid;
        /// A camera operator for the trailer: finds a clear angle on the truck and whatever it is pulling, holds it for a few seconds, cuts.
        void Cine()
        {
            var T = TowTruck.Cur; if (!T) return; var j = Dispatch.I.cur; var a = T.v.Pos; var b = j != null && j.tgt && (j.tgt.Pos - a).magnitude < 45 ? j.tgt.Pos : j != null && j.main && (j.main.Pos - a).magnitude < 45 ? j.main.Pos : a; bool go = T.v.speed > 3; float sep = (a - b).magnitude, d = go ? 8 + T.v.half.z * .8f : 6.5f + sep * .55f + T.v.half.z * .5f; var mid = (a + b) / 2 + Vector3.up * .7f; cutT -= Time.deltaTime; bool jump = (mid - fMid).magnitude > 14; fMid = jump ? mid : U.Damp(fMid, mid, 5, Time.deltaTime);
            if (jump || cutT < 0)
            {
                cutT = go ? 7 : 5.5f; float best = -1, keep = orbit; for (int i = 0; i < 18; i++) { float o = keep + 60 + i * 14; var dr = Quaternion.Euler(-11, o, 0) * Vector3.forward; var q = fMid + dr * d; float sc = UnityEngine.Random.value * .3f; if (Physics.CheckSphere(q, 1.6f, 1 << Lay.World)) sc -= 2; foreach (var t in new[] { a, b, fMid }) if (Physics.Linecast(t + Vector3.up * 1.6f, q, 1 << Lay.World)) sc -= 1; float sun = Vector3.Dot(dr.Flat().normalized, -Sky.I.sun.transform.forward.Flat().normalized); sc += sun * .5f; if (go) sc += Vector3.Dot(dr, T.transform.forward) * .6f; if (sc > best || i == 0) { best = sc; orbit = o; } }
            }
            orbit += Time.deltaTime * 3; CamRig.I.fixedPos = fMid + Quaternion.Euler(-11, orbit, 0) * Vector3.forward * d; CamRig.I.fixedLook = fMid; CamRig.I.snap = true;
        }
        public void Film() { if (film == null) return; if (Environment.GetEnvironmentVariable("CINE") != null) Cine(); CamRig.Cam.Render(); RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); System.IO.File.WriteAllBytes($"{film}/{frame++:00000}.jpg", t.EncodeToJPG(92)); Destroy(t); }
        IEnumerator UiShots()
        {
            Game.I.ToTitle(); yield return Frames(30); yield return Shot("ui_title"); Save.D.story = 3; Save.D.money = 41250; Save.D.xp = Save.XpFor(9); Save.D.trucks.Add(new OwnedTruck { id = Fleet.All[1].id }); Save.D.crew.Add(new Hire { id = "tater" }); GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Game.I.Begin(); yield return Frames(60); yield return Shot("ui_foot"); Player.I.Enter(TowTruck.Cur.v, true); yield return Frames(90); yield return Shot("ui_truck");
            foreach (var t in new[] { "jobs", "map", "trucks", "yard", "crew", "me" }) { Menu.I.Phone(t); yield return Frames(6); yield return Shot("ui_" + t); } Menu.I.PauseMenu(); yield return Frames(3); yield return Shot("ui_pause"); Menu.I.Settings(); yield return Frames(3); yield return Shot("ui_settings"); foreach (int k in new[] { 0, 2, 8 }) { Menu.I.Book(k); yield return Frames(3); yield return Shot("ui_book" + k); } Menu.I.Close(); yield return Frames(2); Game.I.Pause(false); In.touch = true; Talk.Hush(); yield return Frames(150); yield return Shot("ui_touch"); Player.I.Exit(true); yield return Frames(60); yield return Shot("ui_touchfoot"); In.touch = false;
        }
    }
}
