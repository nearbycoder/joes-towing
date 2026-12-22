using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Plays the game the way a person would, through the same controls: walks, drives, reverses, hooks, winches, straps.
    /// The only cheat is skipping the long drives. Run with ./dev.sh -test play (JOBS=tow,ditch TRUCKS=truck_light SEED=1 N=2).
    public static class Autopilot
    {
        static Player P => Player.I; static TowTruck T => TowTruck.Cur; static Job J; static Bot B; static float stuck; static Vector3 lastP; static string act = "";
        static string Env(string k, string d) => Environment.GetEnvironmentVariable(k) ?? d;

        static void Setup() { Ui.Root.enabled = false; In.bot = true; Talk.fast = true; Mini.auto = true; bool film = Env("FILM", "") != ""; if (film) Bot.film = Env("FILM", ""); CamRig.Cam.enabled = film; Time.captureDeltaTime = film ? 1 / 30f : 1 / 40f; if (Env("TALK", "") != "") { Talk.fast = false; Time.captureDeltaTime = 0; AudioListener.volume = 0; Application.targetFrameRate = 60; } /* real time, silently, with every line spoken: are any of them on top of each other? */ Save.D.christmas = false; UnityEngine.Random.InitState(int.Parse(Env("SEED", "1"))); Sky.I.frozen = true; Sky.I.hour = Save.D.hour = float.Parse(Env("HOUR", "11")); Sky.I.Set(Wx.Clear, true); }
        static void Idle() { In.bMove = Vector2.zero; In.bLever = In.bWinch = In.bBoomEl = In.bBoomYaw = In.bBoomExt = 0; In.bBrake = false; In.bHeld.Clear(); }

        public static IEnumerator All(Bot b)
        {
            B = b; Setup(); Save.D.xp = Save.XpFor(20); Save.D.money = 9999999; Save.D.story = 99; foreach (var d in Fleet.All) if (Save.Truck(d.id) == null) Save.D.trucks.Add(new OwnedTruck { id = d.id }); GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Game.I.Begin(); yield return null; Talk.Hush(); int ok = 0, bad = 0;
            string jobs = Env("JOBS", "tow,ditch,roll,river,repo,side,cows,fragile,bridge,crane,haul,sleigh"); int n = int.Parse(Env("N", "1")); var tr = Env("TRUCKS", ""); var list = new List<(string, string)>();
            foreach (var k in jobs.Split(',')) if (k.StartsWith("s:")) list.Add((k, "")); else for (int i = 0; i < n; i++) foreach (var d in Fleet.All) { if (tr != "" && Array.IndexOf(tr.Split(','), d.id) < 0) continue; if (k == "haul" ? d.rig != Rig.Trailer : d.rig == Rig.Trailer && tr == "") continue; if (k == "crane" && !d.crane) continue; list.Add((k, d.id)); }
            if (jobs == "story") { list.Clear(); int a = int.Parse(Env("FROM", "0")), z = int.Parse(Env("TO", (Story.Count - 1).ToString())); for (int i = a; i <= z; i++) list.Add(("s:" + i, "")); }
            foreach (var (k, tid) in list)
            {
                Job j; string id = tid; if (k.StartsWith("s:")) { Save.D.story = int.Parse(k[2..]); j = Story.Next(); if (j == null) { Bot.Log("no story " + k); continue; } id = tr != "" ? tr : Fleet.All.Find(x => j.Fits(x) && (j.need != "none" || x.id == "truck_light"))?.id; } else { j = Jobs.Kind(k, Fleet.Get(tid)); if (j != null && !j.Fits(Fleet.Get(tid))) { Bot.Log($"skip {k} {tid} (needs {j.NeedText})"); continue; } }
                if (id == null) { Bot.Log("no truck fits " + j.title); bad++; continue; }
                // start each run from a clean street somewhere near the shop
                Idle(); if (P.inCar) P.Exit(true); Traffic.I.ClearAll(); Game.I.SpawnTruck(id, new Vector3(236, .15f, -24), 0); yield return Secs(.5f); P.Enter(T.v, true); float t0 = Time.time, real = Time.realtimeSinceStartup; long m0 = Save.D.money; J = j; stuck = 0; oops = ""; T.oops += s => oops += s + " "; Dispatch.I.Accept(j); float limit = k is "haul" or "s:15" ? 420 : 300; while (!j.done && Time.time - t0 < limit) { yield return Step(j); }
                bool good = j.done && !j.failed; if (good) ok++; else bad++; string dist = j.tgt ? $" tgt {j.tgt.def.id} at {j.tgt.Pos} up {j.tgt.transform.up.y:0.00} me {P.Pos} truck {T.v.Pos}" : ""; Debug.Log($"{(good ? "PASS" : "FAIL")} {j.id} {k} [{id}] {(j.main ? j.main.def.id : "-")} t={Time.time - t0:0}s real={Time.realtimeSinceStartup - real:0}s pay={j.pay} xp={j.xp} {oops}" + (good ? "" : $" phase={j.phase} act={act} obj='{j.objective}' hint='{j.hint}' why='{j.failWhy}' prompt='{Hud.Prompt}'{dist}"));
                if (!good) { Idle(); yield return Photo($"fail_{j.id}_{k.Replace(":", "")}_{id}", j); Dispatch.I.Cancel("test"); } yield return Secs(1); Idle(); if (P.inCar) P.Exit(true); if (T.load) T.Unhook(); P.Warp(new Vector3(222, .2f, -26), 0); T.Reset(new Vector3(236, .3f, -24), 0); yield return Secs(.3f); if (Dispatch.I.cur != null) Dispatch.I.Cancel(""); j.Clean();
            }
            Bot.Log($"DONE ok={ok} bad={bad}"); Time.captureDeltaTime = 0;
        }
        /// Joe against a parked car: he must not get in, and it must not move.
        public static IEnumerator Wall()
        {
            Setup(); Save.D.story = 99; Menu.I.Close(); Game.I.Begin(); yield return null; Talk.Hush(); foreach (var y in new[] { 0f, 90, 45 })
            {
                var c = Vehicle.Spawn("sedan", new Vector3(250, .2f, -40), y); P.Warp(new Vector3(250, .2f, -47), 0); yield return Secs(1); var at = c.Pos; float deep = 9, t = 0; while (t < 4) { t += Time.deltaTime; Steer(Vector3.forward, 1); In.bMove.y = 1; CamRig.I.yaw = 0; In.bMove.x = 0; var l = c.transform.InverseTransformPoint(P.transform.position) - c.center; deep = Mathf.Min(deep, Mathf.Max(Mathf.Abs(l.x) - c.half.x, Mathf.Abs(l.z) - c.half.z)); yield return null; } Idle(); float a = (c.Pos - at).magnitude; bool over = P.transform.position.y > .5f;
                P.Warp(c.Pos + new Vector3(.3f, -.5f, .2f), 0); at = c.Pos; float v = 0; t = 0; while (t < 1.5f) { t += Time.deltaTime; v = Mathf.Max(v, c.rb.linearVelocity.magnitude); yield return null; } Debug.Log($"{(deep > -.12f && (P.Pos - c.Pos).Flat().magnitude > .9f && a < .1f && v < 1 ? "PASS" : "FAIL")} wall yaw {y}: closest {deep:0.00} m, on top {over}, car moved {a:0.00} m; stood inside it: top speed {v:0.0}, moved {(c.Pos - at).magnitude:0.00}, joe {P.transform.position}, out by {(P.Pos - c.Pos).Flat().magnitude:0.0}"); UnityEngine.Object.Destroy(c.gameObject); yield return null;
            }
        }
        /// Hang a car off the rotator and throw it at the truck: it has to knock and come back, not pass through.  ./play.sh "TEST=swing CAR=hatch"
        public static IEnumerator Swings(Bot b)
        {
            Setup(); CamRig.Cam.enabled = true; Save.D.story = 99; Menu.I.Close(); Game.I.Begin(); Sky.I.frozen = true; Sky.I.hour = 11; Sky.I.Set(Wx.Clear, true); yield return null; Talk.Hush(); string car = Env("CAR", "hatch"); var fix = new WaitForFixedUpdate();
            foreach (var (n, turn, push) in new[] { ("tail", 0f, new Vector3(0, 0, 5)), ("side", 70f, new Vector3(6, 0, 0)), ("cab", 125f, new Vector3(5, 0, -2)), ("sweep", 90f, Vector3.zero), ("hoist", 0f, Vector3.zero) })
            {
                Game.I.SpawnTruck("truck_rotator", new Vector3(236, .3f, -30), 0); P.Warp(new Vector3(236, .3f, -56), 0); T.v.handbrake = true; yield return Secs(1); for (float t = 0; t < 14 && (T.boomA < 38 || Mathf.Abs(T.turn - turn) > 1); t += .02f) { T.Boom(T.boomA < 38 ? 1 : 0, Mathf.Clamp((turn - T.turn) / 3, -1, 1), 0, .02f); yield return fix; }
                yield return fix; var tip = (T.lines[0].src.position + T.lines[1].src.position) / 2; var c = Vehicle.Spawn(car, new Vector3(tip.x, 2.2f, tip.z), turn > 50 ? 0 : 90); for (int i = 0; i < 2; i++) { float z = c.center.z + c.half.z * (i == 0 ? .4f : -.4f); T.Attach(T.lines[i], c, new Vector3(0, c.Top(z), z), "lifting strap"); T.lines[i].len = T.lines[i].Dist - .1f; } T.sel = 2; yield return Secs(2);
                float deep = 0, back = 0, top = 0, tt = 0; int k = 0, shots = 0; Bot.wild = 0; c.rb.linearVelocity = T.transform.TransformVector(push); var mine = T.GetComponentsInChildren<Collider>(); var his = c.GetComponentsInChildren<Collider>(); CamRig.I.fixedPos = T.transform.TransformPoint(new Vector3(turn > 0 ? 15 : 13, 5.5f, turn > 100 ? 13 : -15)); CamRig.I.fixedLook = T.transform.TransformPoint(new Vector3(0, 3, -1)); CamRig.I.snap = true; bool pic = false;
                while (tt < 9)
                {
                    tt += .02f; if (n == "sweep") T.Boom(0, tt < 7 ? 1 : 0, 0, .02f); if (n == "hoist") T.Winch(1, .02f); yield return fix; top = Mathf.Max(top, c.rb.linearVelocity.magnitude);
                    foreach (var x in mine) if (x.enabled && !x.isTrigger) foreach (var y in his) if (Physics.ComputePenetration(x, x.transform.position, x.transform.rotation, y, y.transform.position, y.transform.rotation, out _, out float d)) deep = Mathf.Max(deep, d);
                    if (c.bonks > k) { k = c.bonks; pic = shots < 2; } if (k > 0) back = Mathf.Max(back, -Vector3.Dot(c.rb.linearVelocity, T.transform.TransformVector(push).normalized)); if (pic) { pic = false; yield return b.Shot($"swing_{car}_{n}_{shots++}"); }
                }
                yield return b.Shot($"swing_{car}_{n}_end"); Debug.Log($"{(deep < .2f && Bot.wild == 0 && top < 9 && (k > 0 || n == "sweep") && T.lines[0].Attached ? "PASS" : "FAIL")} swing {car} {n}: knocks {k}, deepest overlap {deep:0.00} m, comes back at {back:0.0} m/s, top speed {top:0.0}, wild {Bot.wild}, ends {T.transform.InverseTransformPoint(c.Pos)} spin {c.rb.angularVelocity.magnitude:0.0}"); UnityEngine.Object.Destroy(c.gameObject); yield return null;
            }
            CamRig.I.fixedPos = null;
        }
        /// A whole first day: start a new game, take the training, then answer the phone.  ./play.sh "TEST=school"
        public static IEnumerator School(Bot b)
        {
            B = b; Setup(); Save.D = new SaveData { story = int.Parse(Env("STORY", "0")) }; bool pics = Env("PIC", "") != ""; if (pics) { Ui.Root.enabled = true; CamRig.Cam.enabled = true; } GameObject.Find("title")?.SetActive(false); Menu.I.Close(); Game.I.Fresh(); float t0 = Time.time; while (!Training.On && Time.time - t0 < 20) yield return null; J = Dispatch.I.cur; string last = ""; var seen = new HashSet<string>(); var j = J; int shot = 0; yield return null;
            while (Training.On && Time.time - t0 < 240)
            {
                string now = j.phase + "|" + j.objective + (j.phase == "load" && T.v.speed < -.7f ? "." + (int)(U.FlatDist(T.HitchPos, j.tgt.Pos) / 3) : "") + (j.phase == "drag" ? T.Held != null ? "h" : T.lines[0].Attached ? "a" : "" : ""); if (now != last) { last = now; Bot.Log($"t={Time.time - t0:0} {now}"); if (pics && seen.Add(now)) { Idle(); In.bBrake = P.inCar; yield return Secs(1.2f); yield return b.Shot($"school_{shot++:00}"); } } if (P.locked || Game.I.cinema || P.busy > 0) { yield return null; continue; } Idle();
                switch (j.phase)
                {
                    case "talk": if (U.FlatDist(P.Pos, j.marker.Value) > 1.7f) { yield return Walk(() => j.marker ?? P.Pos, 1.5f, () => j.phase != "talk"); } yield return Press(Act.Use); break; case "enter": yield return In_(); break; case "gate": DriveAt(j.marker.Value, j.objective.StartsWith("Stop") ? Mathf.Min(4, U.FlatDist(T.v.Pos, j.marker.Value) * .55f) : 4.5f); if (j.objective.StartsWith("Stop") && U.FlatDist(T.v.Pos, j.marker.Value) < 1.6f) { In.bMove = Vector2.zero; In.bBrake = true; } yield return null; break;
                    case "load": if (Env("WARP", "") != "") { yield return LoadLift(j, j.tgt); break; } { T.Near(out _, out var dl, 40); if (T.CanHook(out var o, out _) && o == j.tgt) { In.bBrake = true; if (Mathf.Abs(T.v.speed) < .3f) yield return Press(Act.Use); else yield return null; break; } var aim = j.tgt.transform.forward; float he = Vector3.SignedAngle(T.transform.forward.Flat(), aim, Vector3.up); In.bMove = new Vector2(0, T.v.speed > -1.3f ? -.6f : 0); yield return null; } break;
                    case "raise": In.bLever = 1; yield return null; break; case "deliver": { var d = j.marker.Value; var v = j.tgt; if (U.FlatDist(v.Pos, d) < 4) { In.bBrake = true; if (Mathf.Abs(T.v.speed) < .4f) yield return Press(Act.Use); else yield return null; break; } var wp = T.v.Pos.z < -47 || T.v.Pos.x < 252 ? new Vector3(246.5f, 0, -24) : new Vector3(254, 0, -56); if (T.transform.forward.z > .3f && T.v.Pos.x < 252) wp = new Vector3(246.5f, 0, T.v.Pos.z + 7); DriveAt(wp, 3.2f); yield return null; } break;
                    case "drag": yield return Drag(j, j.tgt); break; default: if (j.objective.StartsWith("Have")) CamRig.I.yaw += Time.deltaTime * 90; yield return null; break;
                }
            }
            bool ok = !Training.On && Save.Flag("trained") && Time.time - t0 > 30; Idle(); yield return Secs(4); if (pics) yield return b.Shot($"school_{shot++:00}"); if (Save.D.story == 0) { Menu.I.Phone("jobs"); for (int i = 0; i < 5; i++) yield return null; if (pics) yield return b.Shot($"school_{shot++:00}"); var o = Dispatch.I.offers.Find(x => x.id == "first"); Menu.I.Close(); if (o == null) ok = false; else Dispatch.I.Accept(o); for (int i = 0; i < 5; i++) yield return null; ok &= Dispatch.I.cur != null && !Coach.On; } Debug.Log($"{(ok ? "PASS" : "FAIL")} training t={Time.time - t0:0}s at '{last}' act={act} hint='{j.hint}' prompt='{Hud.Prompt}' money {Save.D.money} truck {T.v.Pos} joe {P.Pos}"); Time.captureDeltaTime = 0;
        }
        static string oops;
        static IEnumerator Photo(string n, Job j) { CamRig.Cam.enabled = true; var f = j.tgt ? j.tgt.Pos : P.Pos; var o = T.v.Pos; var mid = (f + o) / 2; if ((f - o).magnitude > 24) mid = f; CamRig.I.fixedLook = mid; CamRig.I.fixedPos = mid + new Vector3(7, 7, 10); CamRig.I.snap = true; yield return Secs(.2f); yield return B.Shot(n); CamRig.I.fixedPos = null; CamRig.Cam.enabled = false; }
        static IEnumerator Secs(float t) { while ((t -= Time.deltaTime) > 0) yield return null; }

        // ------------------------------------------------------------------ deciding
        static IEnumerator Step(Job j)
        {
            Idle(); if (Talk.I.Speaking || P.locked || Game.I.cinema || P.busy > 0) { act = $"wait speaking {Talk.I.Speaking} locked {P.locked} cinema {Game.I.cinema} busy {P.busy}"; yield return null; yield break; }
            var talk = j.people.Find(p => p && p.onTalk != null); if (talk) { act = "talk"; yield return Out(); yield return Walk(() => talk ? talk.transform.position : P.Pos, 1.6f, () => talk.onTalk == null); yield return Press(Act.Use); yield return Secs(.2f); yield break; }
            if (j.id == "haul" || j.objective.StartsWith("Load the cars") || j.objective == "Raise the ramps") { yield return Haul(j); yield break; }
            var sp = j.spots.Find(s => Spot.all.Contains(s) && (s.when == null || s.when())); if (sp != null) { act = "spot"; yield return Out(); yield return Walk(() => sp.P, 1.1f, () => !j.spots.Contains(sp) || !Spot.all.Contains(sp)); float t = 0; In.bHeld.Add(Act.Use); In.bDown.Add(Act.Use); while (Spot.all.Contains(sp) && t < 3) { t += Time.deltaTime; yield return null; } In.bHeld.Clear(); yield break; }
            if (j.objective.StartsWith("Scare the geese")) { act = "geese"; yield return In_(); In.bHeld.Add(Act.Horn); In.bMove.y = U.FlatDist(P.Pos, j.main.Pos) > 9 ? .4f : 0; yield return null; yield break; }
            if (j.objective.StartsWith("Herd")) { yield return Herd(j); yield break; }
            if (j.objective.StartsWith("Lift it down")) { yield return Crane(j); yield break; }
            if (j.objective == "Get in The Regret" || j.objective == "Get to your truck!") { yield return In_(); yield break; }
            if (j.objective == "Get out of here!") { act = "flee"; yield return In_(); WarpNear(P.Pos + new Vector3(140, 0, 0), 0); yield return Secs(.5f); yield break; }
            if (j.marker != null && j.phase == "go") { yield return Go(j.marker.Value, j.markerR); yield break; }
            if (j.phase == "load" && j.tgt) { if (T.def.rig == Rig.Deck) yield return LoadDeck(j, j.tgt); else yield return LoadLift(j, j.tgt); yield break; }
            if (j.phase == "raise") { act = "raise"; In.bLever = 1; yield return null; yield break; }
            if (j.phase == "drag" && j.tgt) { yield return Drag(j, j.tgt); yield break; }
            if (j.phase == "deliver" && j.tgt) { yield return Deliver(j, j.tgt); yield break; }
            act = "idle"; yield return null;
        }

        // ------------------------------------------------------------------ hands and feet
        static IEnumerator Press(Act a) { In.bDown.Add(a); yield return null; yield return null; }
        static IEnumerator Out() { if (!P.inCar) yield break; float t = 0; while (P.inCar && t < 8) { t += Time.deltaTime; Idle(); In.bBrake = true; if (Mathf.Abs(P.inCar.speed) < 2) In.bDown.Add(Act.Enter); yield return null; } if (P.inCar) P.Exit(true); Idle(); yield return null; }
        static IEnumerator In_() { if (P.InTruck) yield break; if (P.inCar) yield return Out(); yield return Walk(() => T.v.door ? T.v.door.position : T.transform.position, 1.0f, () => P.InTruck); for (int i = 0; i < 6 && !P.InTruck; i++) yield return Press(Act.Enter); if (!P.InTruck) { Debug.Log("INFO had to force entry"); P.Enter(T.v, true); } }
        static IEnumerator Walk(Func<Vector3> to, float r, Func<bool> quit = null)
        {
            float t = 0, still = 0; int side = 1; while (t < 40) { if (quit != null && quit()) break; if (P.inCar) break; var d = (to() - P.Pos).Flat(); if (d.magnitude < r) break; t += Time.deltaTime; if (P.body.speed > 1 && (P.Pos - lastP).magnitude < P.body.speed * Time.deltaTime * .25f) still += Time.deltaTime; else still = Mathf.Max(0, still - Time.deltaTime * .5f); lastP = P.Pos; if (still > .5f) { still = 0; side = -side; float q = 0; while (q < .7f) { q += Time.deltaTime; Steer(Quaternion.Euler(0, 75 * side, 0) * d, 1); yield return null; } continue; } if (t > 14) { P.Warp(to() - d.normalized * r * .7f + Vector3.up * .3f, 0); Debug.Log($"INFO walk shortcut {act} from {P.Pos} to {to()}"); break; } Steer(d, d.magnitude > 3 ? 1 : .6f); In.bMove = Vector2.ClampMagnitude(In.bMove, 1); yield return null; }
            In.bMove = Vector2.zero; yield return null; var f = (to() - P.Pos).Flat(); if (!P.inCar && f.magnitude > .1f) P.transform.rotation = Quaternion.LookRotation(f); yield return null;
        }
        static void Steer(Vector3 d, float k) { var l = Quaternion.Euler(0, -CamRig.I.yaw, 0) * d.normalized; In.bMove = new Vector2(l.x, l.z) * k; }

        // ------------------------------------------------------------------ driving
        static void Park(Vector3 p, Quaternion q) { p.y = Ground(p) + .1f; if (P.inCar && P.inCar != T.v) P.Exit(true); T.Reset(p, q.eulerAngles.y); }
        static float Ground(Vector3 p) => Physics.Raycast(new Vector3(p.x, p.y + 2.6f, p.z), Vector3.down, out var h, 30, 1 << Lay.World) ? h.point.y : Map.Height(p.x, p.z);
        static void WarpNear(Vector3 p, float back) { var e = Map.NearestEdge(p, out float s, out _); var q = Map.Along(e, Mathf.Clamp(s - back, 6, Mathf.Max(6, e.len - 6)), out var d); World.I.focus = q; World.I.Stream(); Physics.SyncTransforms(); Park(q, Quaternion.LookRotation(d)); if (!P.inCar) P.Enter(T.v, true); CamRig.I.Behind(T.transform.eulerAngles.y); }
        static string blocked; static bool Free(Vector3 p, Quaternion q, Vehicle ignore) { var h = T.v.half + new Vector3(.2f, -.15f, .3f); p.y = Ground(p); if (ignore && Mathf.Abs(p.y - Ground(ignore.Pos)) > .8f) return false; foreach (var c in Physics.OverlapBox(p + q * T.v.center + Vector3.up * .22f, h, q, 1 << Lay.World | 1 << Lay.Vehicle)) { var v = c.GetComponentInParent<Vehicle>(); if (v && (v == T.v || v == T.trailer)) continue; blocked = c.name + " of " + c.transform.parent?.name + " " + " " + c.bounds.center + (v ? " car" : ""); return false; } return true; }
        public static void DriveAt(Vector3 p, float top) { var v = T.v; var l = v.transform.InverseTransformPoint(p); float a = Mathf.Atan2(l.x, Mathf.Max(.5f, l.z)) * Mathf.Rad2Deg; In.bMove.x = Mathf.Clamp(a / (v.speed > 12 ? 12 : 25), -1, 1); In.bMove.y = v.speed < top ? 1 : v.speed > top + 2 ? -1 : 0; }
        static IEnumerator Go(Vector3 p, float r)
        {
            act = "go"; yield return In_(); if (U.FlatDist(P.Pos, p) > 75) { WarpNear(p, 48); yield return Secs(.6f); } float t = 0; while (J.marker != null && J.phase == "go" && t < 14 && !J.done && U.FlatDist(P.Pos, p) > Mathf.Max(6, r - 6)) { t += Time.deltaTime; var e = Map.NearestEdge(P.Pos, out float s, out _); var ahead = Map.Along(e, s + 8, out var d); DriveAt(U.FlatDist(P.Pos, p) < 28 ? p : ahead, 9); yield return null; }
            Idle(); In.bBrake = true; float w = 0; while (Mathf.Abs(T.v.speed) > .5f && w < 4) { w += Time.deltaTime; In.bMove.y = T.v.speed > 1 ? -1 : 0; yield return null; } if (t >= 14 && J.marker != null) { Debug.Log($"INFO drive shortcut, {U.FlatDist(P.Pos, p):0} m left"); WarpNear(p, r * .3f); yield return Secs(.5f); } Idle(); yield return null;
        }

        // ------------------------------------------------------------------ wheel lift
        static IEnumerator LoadLift(Job j, Vehicle v)
        {
            act = "backing up"; yield return In_(); if (T.load && T.load != v) T.Unhook(); foreach (var l in T.lines) if (l.held) T.Detach(l); float reach = -T.transform.InverseTransformPoint(T.HitchPos).z; var aim = T.transform.forward; bool found = false; for (int i = 0; i < 30 && !found; i++) { bool front = i % 2 == 0; var h = front ? v.hookF : v.hookR; if (!h) continue; aim = (front ? v.transform.forward : -v.transform.forward).Flat().normalized; float an = i < 6 ? UnityEngine.Random.Range(-5f, 5f) : ((i - 6) / 4 + 1) * 8 * ((i / 2) % 2 * 2 - 1); var q = Quaternion.LookRotation(aim) * Quaternion.Euler(0, an, 0); var o = q * Vector3.forward; var p = h.position + o * (reach + (i < 2 ? 5 : i < 4 ? 3.5f : 2.5f)) + Vector3.Cross(Vector3.up, o) * UnityEngine.Random.Range(-.3f, .3f); if (!Free(p, q, v)) continue; aim = o; Park(p, q); found = true; } if (!found) { act = "no room to back up"; Bot.Log($"{act} to {v.def.id} at {v.Pos}"); yield return Secs(4); yield break; }
            yield return Secs(.7f); float t = 0; while (t < 18 && !T.load && j.phase == "load") { t += Time.deltaTime; var n = T.Near(out _, out var dl, 14); if (!n) { act = $"nothing behind us: hitch to front {T.transform.InverseTransformVector(v.hookF.position - T.HitchPos)} rear {T.transform.InverseTransformVector(v.hookR.position - T.HitchPos)} lift {T.lift:0.00} upright {v.Upright} ai {v.kinematicAI} load {(bool)T.load} parent {(bool)v.transform.parent}"; break; } if (n != v) { act = "wrong car " + n.def.id; } if (T.CanHook(out var o, out _) && o == v) { Idle(); In.bBrake = true; yield return Press(Act.Use); if (T.load) break; } if (Env("TRACE", "") != "" && Mathf.Repeat(t, 1) < Time.deltaTime) Bot.Log($"  t{t:0} dl {dl} v {T.v.speed:0.0} thr {T.v.throttle:0.0} hb {T.v.handbrake} he {Vector3.SignedAngle(T.transform.forward.Flat(), aim, Vector3.up):0} steer {T.v.steerAng:0} wheels {string.Join("", T.v.wheels.ConvertAll(w => w.grounded ? "1" : "0"))}"); float he = Vector3.SignedAngle(T.transform.forward.Flat(), aim, Vector3.up); In.bMove = new Vector2(Mathf.Clamp(dl.x * .9f - he * .09f, -1, 1), T.v.speed > -1.1f ? -.55f : 0); yield return null; }
            if (!T.load && j.phase == "load") Bot.Log($"backup failed t={t:0.0} {act}"); Idle(); yield return null;
        }

        // ------------------------------------------------------------------ cables
        static IEnumerator Cable(Vehicle v, Func<string, bool> pick)
        {
            if (P.inCar) yield return Out(); if (T.Held == null) { act = "grab hook"; var free = T.lines.Find(l => !l.Attached); if (free == null) yield break; yield return Walk(() => T.def.rig == Rig.Deck ? free.src.position : T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear - .7f)), T.def.rig == Rig.Deck ? 2.0f : .9f, null); for (int i = 0; i < 20 && T.Held == null; i++) { if (Hud.Prompt != null && Hud.Prompt.StartsWith("Grab")) yield return Press(Act.Use); else yield return null; } if (T.Held == null) { act = "no hook prompt: " + Hud.Prompt; yield break; } }
            if (Env("TRACE", "") != "") Bot.Log($"  t{Time.time:0} got hook {T.Held != null}"); act = "attach"; var pts = Player.Points(v); var pt = pts.Find(p => pick(p.n)); if (pt.n == null) pt = pts[0]; yield return Walk(() => v.transform.TransformPoint(pt.lp), v.Upright ? 1.7f : 2.05f, null); for (int i = 0; i < 30 && T.Held != null; i++) { if (Hud.Prompt != null && Hud.Prompt.StartsWith("Hook up")) yield return Press(Act.Use); else { P.transform.Rotate(0, 24, 0); yield return null; } } if (T.Held != null) act = "no attach prompt: " + Hud.Prompt; yield return Secs(.6f);
        }
        static IEnumerator LoadDeck(Job j, Vehicle v)
        {
            if (T.lines[0].Attached && T.deckT < 1) T.Detach(T.lines[0]); if (!T.lines[0].Attached)
            {
                act = "deck: park"; var h = v.hookF ? v.hookF : v.hookR; bool found = false; Vector3 o = Vector3.forward; for (int i = 0; i < 6 && !found; i++) { bool front = i % 2 == 0 && j.id is not ("bridge" or "elder"); h = front ? v.hookF : v.hookR; if (!h) continue; o = (front ? v.transform.forward : -v.transform.forward).Flat().normalized; var p = h.position + o * (i < 2 ? 9.5f : 8.2f); var q = Quaternion.LookRotation(o); if (!Free(p, q, v) && i < 5) continue; yield return In_(); Park(p, q); found = true; } bool fr = h == v.hookF; yield return Secs(.6f);
                float t = 0; act = "deck: lower"; while (T.deckT < 1 && t < 9) { t += Time.deltaTime; In.bLever = -1; In.bBrake = true; yield return null; } Idle(); yield return Cable(v, n => n == (fr ? "front" : "rear")); if (!T.lines[0].Attached) yield break;
            }
            act = "deck: winch"; if (Env("TRACE", "") != "") Bot.Log($"  deck winch {v.def.id} at {v.Pos} f {v.transform.forward} up {v.transform.up.y:0.00} truck {T.v.Pos} f {T.transform.forward}"); yield return Walk(() => T.transform.TransformPoint(new Vector3(-2.2f, 0, -2)), 1.0f); float w = 0; bool ok = false; while (w < 30 && !(T.OnDeck(out ok) == v && ok) && T.lines[0].Attached) { w += Time.deltaTime; In.bWinch = 1; if (Env("TRACE", "") != "" && Mathf.Repeat(w, 1) < Time.deltaTime) { var q = T.transform.InverseTransformPoint(v.Pos); Bot.Log($"  w{w:0} rel {q} up {v.transform.up} ten {T.lines[0].tension:0} len {T.lines[0].len:0.0}"); } yield return null; } Idle(); act = $"deck: strap ok={ok} tension={T.lines[0].tension:0}"; yield return Walk(() => T.transform.TransformPoint(new Vector3(-1.9f, 0, T.transform.InverseTransformPoint(v.Pos).z)), .8f); for (int i = 0; i < 12 && !T.Has(v); i++) { if (Hud.Prompt == "Strap it down") yield return Press(Act.Use); else yield return null; } yield return Secs(.9f);
        }
        static int tries; static Vehicle lastDrag;
        static IEnumerator Drag(Job j, Vehicle v)
        {
            if (!v) yield break; if (lastDrag != v) { lastDrag = v; tries = 0; } bool on = T.lines.Exists(l => l.load == v); bool down = !v.Upright; bool bridge = v.Upright && j.id is "bridge" or "elder" && v.Upright, driller = v.def.id == "driller", river = j.objective.Contains("river");
            if (!on)
            {
                act = "drag: park"; tries++; yield return In_(); Vector3 dir; Vector3 pos; float rear = -T.v.Rear;
                if (driller) { dir = Vector3.back; pos = v.transform.position + Vector3.back * (rear + 9); }
                else if (bridge) { dir = -v.transform.forward.Flat().normalized; pos = v.transform.TransformPoint(new Vector3(0, 0, v.Rear)) + dir * (rear + 9.5f); }
                else if (river) { dir = Vector3.right; pos = new Vector3(j.marker != null ? j.marker.Value.x : v.Pos.x, 0, v.Pos.z); pos = v.Pos + dir * (24 + rear + 7); }
                else if (down) { dir = v.transform.up.y < -.5f ? v.transform.right.Flat().normalized * (tries % 2 == 0 ? -1 : 1) : (-v.transform.up).Flat().normalized; pos = v.Pos + dir * (rear + v.half.y * 2 + (tries < 3 ? 4.5f : 3)); if (!Free(pos, Quaternion.LookRotation(dir), v)) for (int i = 0; i < 12; i++) { var d2 = Quaternion.Euler(0, (i / 2 + 1) * 13 * (i % 2 * 2 - 1), 0) * dir; var p2 = v.Pos + d2 * (rear + v.half.y * 2 + 5); if (Free(p2, Quaternion.LookRotation(d2), v)) { dir = d2; pos = p2; break; } } }
                else { Map.NearestEdge(v.Pos, out _, out var lane); Map.Along(Map.NearestEdge(v.Pos, out float s, out _), s, out var along); var outw = (v.Pos - lane).Flat().normalized; dir = along; pos = lane - outw * (tries < 3 ? 1.2f : 0f) + along * (rear + 1.5f); }
                if (j.id != "training") Park(pos, Quaternion.LookRotation(dir)); yield return Secs(1);
                if (driller) { float t = 0; while (t < 8) { t += Time.deltaTime; In.bBoomEl = 1; In.bBoomExt = 1; In.bBrake = true; yield return null; } Idle(); }
                var tail = T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear)); if (!v) yield break; string best = null; float bd = down ? -1 : 1e9f; foreach (var (n, lp) in Player.Points(v)) { if (n.StartsWith("lifting")) continue; float d = U.FlatDist(v.transform.TransformPoint(lp), tail); if (down ? n.StartsWith("roof") && d > bd : !n.StartsWith("roof") && d < bd) { bd = d; best = n; } }
                if (T.lines.Count > 1 && down) { yield return Cable(v, n => n == "roof strap, front"); yield return Cable(v, n => n == "roof strap, rear"); T.sel = 2; } else { var b2 = best; yield return Cable(v, n => n == b2); T.sel = 0; } if (!T.lines.Exists(l => l.load == v)) yield break;
            }
            yield return Walk(() => T.transform.TransformPoint(new Vector3(-T.v.half.x - 1.6f, 0, 0)), 1.2f); float w = 0, still = 0; var last = v.Pos; float maxT = 0; while (w < 45 && j.phase == "drag" && T.lines.Exists(l => l.load == v)) { w += Time.deltaTime; bool near = T.lines.TrueForAll(l => !l.Attached || l.Dist < 1.2f); In.bWinch = 1; foreach (var l in T.lines) maxT = Mathf.Max(maxT, l.tension / (l.max * T.pullMul)); still = (v.Pos - last).magnitude < .02f ? still + Time.deltaTime : 0; if (still > 6 || near) break; if (Mathf.Repeat(w, .5f) < Time.deltaTime) last = v.Pos; act = $"drag: winching {w:0}s max tension {maxT:0.00} up {v.transform.up.y:0.00} left {(v.Pos - T.v.Pos).magnitude:0}m still {still:0}"; yield return null; }
            Idle(); if (!v) yield break; if (j.phase == "drag") { Bot.Log($"{act} car {v.Pos} hwy {Map.HwyDist(v.Pos.x, v.Pos.z):0.0} truck {T.v.Pos} dist {T.lines[0].Dist:0.0} len {T.lines[0].len:0.0}"); foreach (var l in T.lines) if (l.load == v) T.Detach(l); yield return Secs(.4f); }
        }

        // ------------------------------------------------------------------ drop it off
        static IEnumerator Deliver(Job j, Vehicle v)
        {
            act = "deliver"; if (!T.Has(v)) { if (T.def.rig == Rig.Deck && T.OnDeck(out _) == v) { yield return In_(); In.bMove.y = .35f; yield return Secs(1.2f); Idle(); In.bBrake = true; yield return Secs(1); } else yield return null; yield break; }
            yield return In_(); var d = j.marker ?? P.Pos; Map.NearestEdge(d, out _, out _); if (U.FlatDist(P.Pos, d) > 60) { float yaw = 0; foreach (var x in Map.Drops) if (U.FlatDist(x.p, d) < 1) yaw = x.yaw; World.I.focus = d; World.I.Stream(); Physics.SyncTransforms(); bool ok = false; float back = v.half.z * 2;
                for (int i = 0; i < 24 && !ok; i++) { int k = i % 12; float a = yaw + 180 + (k + 1) / 2 * 30 * (k % 2 == 0 ? 1 : -1); var q0 = Quaternion.Euler(0, a, 0); ok = true; for (float z = i < 12 ? -17 - (T.def.rig == Rig.Lift ? back : 0) : -14; z < (T.def.rig == Rig.Lift ? v.half.z + 3 : 1) && ok; z += 3) ok = Free(d + q0 * Vector3.forward * z, q0, null); if (ok) Park(d + q0 * Vector3.forward * -17, q0); }
                if (!ok) { Bot.Log($"no clear way in to {d}: {blocked}"); Park(d - Quaternion.Euler(0, yaw + 180, 0) * Vector3.forward * 17, Quaternion.Euler(0, yaw + 180, 0)); } yield return Secs(1); }
            float t = 0; while (t < 12 && T.Has(v) && U.FlatDist(v.Pos, d) > 6.5f) { t += Time.deltaTime; if (Env("TRACE", "") != "" && Mathf.Repeat(t, 1) < Time.deltaTime) Bot.Log($"  deliver t{t:0} v {v.Pos} d {d} truck {T.v.Pos} fwd {T.transform.forward} sp {T.v.speed:0.0}"); var a = T.transform.position + T.transform.forward * 10; var to = (d - v.Pos).Flat(); DriveAt(Vector3.Dot(to, T.transform.forward) > 0 ? d + to.normalized * 9 : a, 3.5f); if (Vector3.Dot(to, T.transform.forward) < -1 && T.def.rig != Rig.Lift) break; yield return null; } Idle(); float w = 0; while (Mathf.Abs(T.v.speed) > .6f && w < 4) { w += Time.deltaTime; In.bBrake = true; yield return null; } if (!T.Has(v)) yield break;
            if (T.def.rig == Rig.Lift) { act = "drop"; for (int i = 0; i < 8 && T.load; i++) { In.bBrake = true; if (Hud.Prompt == "Drop the load") yield return Press(Act.Use); else yield return null; } yield return Secs(1.2f); if (j.phase == "deliver" && !j.done && U.FlatDist(v.Pos, d) > 10.5f) act = "dropped too far out"; }
            else { act = "tilt"; float q = 0; while (T.deckT < 1 && q < 9) { q += Time.deltaTime; In.bLever = -1; In.bBrake = true; yield return null; } Idle(); In.bBrake = true; for (int i = 0; i < 20 && T.Has(v); i++) { if (Hud.Prompt == "Undo the straps") yield return Press(Act.Use); else yield return null; } act = "roll off"; q = 0; while (q < 7 && T.OnDeck(out bool ond) == v && ond) { q += Time.deltaTime; In.bBrake = true; yield return null; } yield return Secs(1); }
        }

        // ------------------------------------------------------------------ odd jobs
        static IEnumerator Herd(Job j)
        {
            act = "herd"; yield return Out(); var c = j.critters.Find(x => x && x.id == "cow" && !x.freed); if (!c || j.marker == null) { yield return null; yield break; } var pen = j.marker.Value; float t = 0; while (c && !c.freed && t < 25 && !j.done) { t += Time.deltaTime; var away = (c.transform.position - pen).Flat().normalized; var want = c.transform.position + away * 3; var d = (want - P.Pos).Flat(); if (Vector3.Dot((P.Pos - c.transform.position).Flat().normalized, away) < .3f) { var side = Vector3.Cross(Vector3.up, away); d = c.transform.position + side * 6 * Mathf.Sign(Vector3.Dot(P.Pos - c.transform.position, side)) + away * 3 - P.Pos; } if (d.magnitude > .4f) Steer(d, 1); else In.bMove = Vector2.zero; yield return null; }
            if (c && !c.freed) act = $"cow will not go: {U.FlatDist(c.transform.position, pen):0} m";
        }
        static IEnumerator Haul(Job j)
        {
            if (j.objective == "Unloading") { yield return null; yield break; } if (j.phase == "go" && j.marker != null && !j.objective.StartsWith("Load")) { if (j.objective.StartsWith("Drive")) { if (U.FlatDist(P.Pos, Map.Auction) > 110) { yield return In_(); World.I.focus = Map.Auction; World.I.Stream(); Physics.SyncTransforms(); Park(Map.Auction + new Vector3(-20, 0, 40), Quaternion.identity); yield return Secs(1); } } else { yield return In_(); if (U.FlatDist(P.Pos, j.marker.Value) > 60) { WarpNear(j.marker.Value, 0); yield return Secs(1.5f); } } In.bBrake = true; yield return null; yield break; }
            if (j.objective == "Raise the ramps") { act = "raise ramps"; if (P.inCar && !P.InTruck) yield return Out(); In.bLever = 1; if (!P.InTruck && U.FlatDist(T.transform.position, P.Pos) > 14) yield return In_(); yield return null; yield break; }
            if (T.ramp > .02f) { act = "lower ramps"; yield return In_(); float t = 0; while (T.ramp > .02f && t < 6) { t += Time.deltaTime; In.bLever = -1; In.bBrake = true; yield return null; } Idle(); yield break; }
            var next = j.cars.Find(c => c && !T.Has(c)); if (!next) { yield return null; yield break; } act = "drive on: " + next.def.id; if (P.InTruck) yield return Out(); if (!P.inCar) { P.Warp(next.transform.position - next.transform.right * (next.half.x + .9f) + Vector3.up * .2f, 0); yield return null; for (int i = 0; i < 6 && !P.inCar; i++) yield return Press(Act.Enter); if (P.inCar != next) { act = "could not get in " + next.def.id; Debug.Log("INFO " + act + " door " + Hud.Door); P.Enter(next, true); } }
            float slot = new[] { 4.25f, -.3f, -4.85f }[Mathf.Min(2, T.strapped.Count)]; var tr = T.trailer.transform; next.Teleport(tr.TransformPoint(new Vector3(UnityEngine.Random.Range(-.15f, .15f), 0, -16)) + Vector3.up * .3f, tr.rotation); yield return Secs(.6f); float w = 0; while (w < 25) { w += Time.deltaTime; var l = tr.InverseTransformPoint(next.Pos); if (l.z > slot - .4f) break; var aim = tr.TransformPoint(new Vector3(0, 0, l.z + 6)); var a = next.transform.InverseTransformPoint(aim); In.bMove = new Vector2(Mathf.Clamp(Mathf.Atan2(a.x, a.z) * 2.2f, -1, 1), next.speed < 3.2f ? .8f : 0); yield return null; }
            Idle(); In.bBrake = true; w = 0; while (Mathf.Abs(next.speed) > .3f && w < 3) { w += Time.deltaTime; In.bMove.y = next.speed > 1 ? -1 : 0; yield return null; } var lz = tr.InverseTransformPoint(next.Pos); act = $"strap {next.def.id} at {lz} up {next.transform.up.y:0.00} prompt {Hud.Prompt}"; for (int i = 0; i < 20 && !T.Has(next); i++) { if (Hud.Prompt == "Park it here and strap it") yield return Press(Act.Use); else yield return null; } if (!T.Has(next)) Debug.Log("INFO " + act); Idle(); if (P.inCar) yield return Out();
        }
        static float near; static IEnumerator Crane(Job j)
        {
            var c = j.main; if (!T.lines.Exists(l => l.load == c))
            {
                act = "crane: park"; yield return In_(); Map.NearestEdge(c.Pos, out float s, out var on); Map.Along(Map.NearestEdge(c.Pos, out _, out _), s, out var al); var outw = (c.Pos - on).Flat(); near = near == 0 || U.FlatDist(T.v.Pos, c.Pos) > 25 ? 3.2f : Mathf.Min(near + 1.6f, Mathf.Max(3.2f, outw.magnitude - 6)); Park(on + outw.normalized * near + al * 3, Quaternion.LookRotation(al)); yield return Secs(1);
                act = "crane: swing"; yield return Swing(c.Pos, 12, 0); yield return Cable(c, n => n.StartsWith("lifting strap, front")); yield return Cable(c, n => n.StartsWith("lifting strap, rear")); T.sel = 2; if (!T.lines.Exists(l => l.load == c)) yield break;
            }
            act = "crane: lift"; if (P.inCar) yield return Out(); float t = 0; float y0 = c.transform.position.y; while (t < 14 && c.transform.position.y < y0 + 1.0f) { t += Time.deltaTime; In.bWinch = 1; if (T.boomA < 50) In.bBoomEl = 1; act = $"crane: lift y {c.transform.position.y:0.0} boom {T.boomA:0} tens {T.lines[0].tension:0}"; yield return null; } Idle();
            act = "crane: over the road"; var target = T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear - 6)); if (c.Pos.y > 1.9f && U.FlatDist(c.Pos, T.v.Pos) < 7) for (float up = 0; up < 5; up += Time.deltaTime) { In.bWinch = 1; yield return null; } yield return Swing(target, 14, 1); act = "crane: lower"; t = 0; while (t < 12 && j.objective.StartsWith("Lift") && c.transform.position.y > .9f) { t += Time.deltaTime; In.bWinch = -1; yield return null; } Idle(); yield return Secs(2); if (!j.done && j.objective.StartsWith("Lift")) Debug.Log($"INFO lowered: middle {c.Pos.y:0.00} up {c.transform.up.y:0.00} lines {T.lines.FindAll(l => l.load == c).Count} speed {c.rb.linearVelocity.magnitude:0.00} bonks {c.bonks} from the truck {T.transform.InverseTransformPoint(c.Pos)} half {c.half}");
        }
        /// Swing the boom until its tip is over a point.
        static IEnumerator Swing(Vector3 p, float secs, int keep)
        {
            float t = 0; while (t < secs) { t += Time.deltaTime; var a = (T.lines[0].src.position + T.lines[^1].src.position) / 2 - T.transform.position; var pv = U.Find(T.v.model, "turntable").position; var tip = (a + T.transform.position - pv).Flat(); var want = (p - pv).Flat(); float dy = Vector3.SignedAngle(tip, want, Vector3.up); float dr = want.magnitude - tip.magnitude; In.bBoomYaw = Mathf.Abs(dy) > 1 ? Mathf.Clamp(dy / 6, -1, 1) : 0; In.bBoomExt = keep == 1 ? 0 : Mathf.Clamp(dr, -1, 1); In.bBoomEl = keep == 1 ? 0 : T.boomA < 24 ? 1 : dr < -.6f && T.ext < .05f ? 1 : 0; if (Mathf.Abs(dy) < 1.5f && (keep == 1 || Mathf.Abs(dr) < .5f)) break; yield return null; }
            Idle(); yield return null;
        }

        /// Does it turn like a truck?
        static IEnumerator TurnTest(string id)
        {
            foreach (var dir in new[] { 1, -1 }) { T.Reset(new Vector3(232, .3f, -40), 0); yield return Secs(.8f); float a0 = 0, last = T.transform.eulerAngles.y, t = 0; while (t < 4) { t += Time.deltaTime; In.bMove = new Vector2(1, T.v.speed * dir < 2.5f ? dir * .7f : 0); a0 += Mathf.DeltaAngle(last, T.transform.eulerAngles.y); last = T.transform.eulerAngles.y; yield return null; } Bot.Log($"turn {id} dir {dir}: {a0:0} deg in 4 s, speed {T.v.speed:0.0}, inertia {T.v.rb.inertiaTensor}, at {T.v.Pos}"); Idle(); }
        }

        // ------------------------------------------------------------------ real driving, no shortcuts
        public static IEnumerator Roads(Bot b)
        {
            B = b; Setup(); Save.D.story = 99; foreach (var d in Fleet.All) if (Save.Truck(d.id) == null) Save.D.trucks.Add(new OwnedTruck { id = d.id }); Menu.I.Close(); Game.I.Begin(); yield return null; Talk.Hush(); if (Env("SNOW", "") != "") { Sky.I.frozen = true; Sky.I.Set(Wx.Snow, true); } var tr = Env("TRUCKS", ""); foreach (var d in Fleet.All)
            {
                if (tr != "" && Array.IndexOf(tr.Split(','), d.id) < 0) continue; for (int pass = 0; pass < 2; pass++)
                {
                    Traffic.I.ClearAll(); Game.I.SpawnTruck(d.id, new Vector3(236, .15f, -24), 0); yield return Secs(.5f); P.Enter(T.v, true); if (pass == 0) yield return TurnTest(d.id); if (Env("TURN", "") != "") continue; WarpNear(new Vector3(260, 0, 0), 0); yield return Secs(1); Vehicle load = null; if (pass == 1) { if (d.rig != Rig.Lift) continue; load = Vehicle.Spawn(d.maxTow > 20000 ? "semi" : d.maxTow > 9000 ? "boxtruck" : "sedan", T.transform.position - T.transform.forward * 20, T.transform.eulerAngles.y); load.dead = true; float reach = T.HitchPos.z; load.Teleport(T.HitchPos - (load.hookF.position - load.transform.position) - T.transform.forward * .4f + Vector3.up * .1f, T.transform.rotation); yield return Secs(.4f); if (!T.Hook()) { Bot.Log($"{d.id} hook failed"); continue; } T.strapBonus = true; float q = 0; while (q < 3) { q += Time.deltaTime; In.bLever = 1; yield return null; } Idle(); }
                    var goal = Map.Drops[pass == 0 ? 3 : 2].p; var path = Map.Route(P.Pos, goal, T.transform.forward); float len = 0; for (int i = 1; i < path.Count; i++) len += (path[i] - path[i - 1]).magnitude; float t = 0, top = 0, worst = 1, off = 0; int k = 0; float cr = Save.D.crashes; float bt = 0; int stucks = 0; T.maxG = 0; float yawErr = 0;
                    while (t < 260 && U.FlatDist(P.Pos, path[^1]) > 18) { t += Time.deltaTime; var v = T.v; while (k + 1 < path.Count && U.FlatDist(path[k], P.Pos) < 7 + v.speed * .45f) k++; float turn = 0; Vector3 a = path[k]; for (int i = k; i + 2 < path.Count && U.FlatDist(path[i], P.Pos) < 14 + v.speed * v.speed / 7; i++) turn = Mathf.Max(turn, Vector3.Angle(path[i + 1] - path[i], path[i + 2] - path[i + 1]) / Mathf.Max(3, (path[i + 1] - path[i]).magnitude) * 6); float want = Mathf.Lerp(d.id == "truck_hauler" ? 22 : 24, 5.5f, Mathf.InverseLerp(4, 34, turn)); foreach (var o in Vehicle.all) if (o != v && o != load && o != T.trailer) { var l = v.transform.InverseTransformPoint(o.Pos); if (l.z > 0 && l.z < 10 + v.speed * 1.6f && Mathf.Abs(l.x) < 2.2f) want = Mathf.Min(want, Mathf.Max(0, o.speed + (l.z - 12) * .3f)); } DriveAt(a, want); In.bMove.y = Mathf.Clamp((want - v.speed) * .5f, -1, 1); top = Mathf.Max(top, v.speed); worst = Mathf.Min(worst, v.transform.up.y); if (load) yawErr = Mathf.Max(yawErr, Vector3.Angle(load.transform.forward.Flat(), v.transform.forward.Flat())); if (v.speed < .5f) { bt += Time.deltaTime; if (bt > 12) { stucks++; Vehicle bk = null; float bz = 40; foreach (var o in Vehicle.all) { if (o == v || o == load || o == T.trailer) continue; var l = v.transform.InverseTransformPoint(o.Pos); if (l.z > 0 && l.z < bz && Mathf.Abs(l.x) < 2.4f) { bz = l.z; bk = o; } } Bot.Log($"stuck at {v.Pos} behind {(bk ? $"{bk.def.id} {bz:0.0} m sp {bk.speed:0.0} ai {bk.kinematicAI} par {bk.frozen} at {bk.Pos} " + Traffic.I.Why(bk) : "nothing")} want {want:0.0} | {v.State} {(T.trailer ? "TRAILER " + T.trailer.State : "")} near {string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(Physics.OverlapBox(v.transform.TransformPoint(v.center), v.half + new Vector3(.4f, 0, .6f), v.transform.rotation), c => c.name + "/" + c.transform.root.name)), x => x))}"); bt = 0; WarpNear(P.Pos + (path[k] - P.Pos).normalized * 25, 0); } } else bt = 0; if (load && !T.load) break; yield return null; }
                    Idle(); Debug.Log($"{(U.FlatDist(P.Pos, path[^1]) < 25 && worst > .7f && stucks < 2 ? "PASS" : "FAIL")} drive [{d.id}] {(load ? load.def.id : "empty")} {len:0} m in {t:0}s avg {len / t * 2.237f:0} mph top {top * 2.237f:0} mph minUp {worst:0.00} crashes {Save.D.crashes - cr} stuck {stucks} maxG {T.maxG:0.0} swing {yawErr:0} load {(load ? T.load ? "kept" : "LOST" : "-")} left {U.FlatDist(P.Pos, path[^1]):0} at {P.Pos}"); if (U.FlatDist(P.Pos, path[^1]) > 25) { J = null; CamRig.Cam.enabled = true; CamRig.I.fixedLook = P.Pos; CamRig.I.fixedPos = P.Pos + new Vector3(8, 8, 10); CamRig.I.snap = true; yield return Secs(.2f); yield return B.Shot($"faildrive_{d.id}_{pass}"); CamRig.I.fixedPos = null; CamRig.Cam.enabled = false; } if (load) { T.Unhook(); UnityEngine.Object.Destroy(load.gameObject); } yield return Secs(.2f);
                }
            }
        }
    }
}
