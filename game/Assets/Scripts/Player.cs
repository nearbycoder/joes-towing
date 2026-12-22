using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    /// Something Joe can walk up to and use.
    public class Spot
    {
        public static readonly List<Spot> all = new(); public Vector3 pos; public Transform follow; public Vector3 off; public string label; public Action act; public float r = 1.8f, hold; public Func<bool> when; public bool marker = true, fromTruck; public string sfx; public Pose pose = Pose.Stand; public float progress;
        public Vector3 P => follow ? follow.TransformPoint(off) : pos;
        public static Spot Add(string label, Vector3 p, Action a, float hold = 0, float r = 1.9f) { var s = new Spot { label = label, pos = p, act = a, hold = hold, r = r }; all.Add(s); return s; }
        public static Spot On(string label, Transform t, Vector3 off, Action a, float hold = 0, float r = 1.9f) { var s = Add(label, off, a, hold, r); s.follow = t; s.off = off; return s; }
        public void Remove() => all.Remove(this);
    }

    /// Joe. On foot, behind the wheel, and holding a hook.
    [DefaultExecutionOrder(-20)]
    public class Player : MonoBehaviour
    {
        public static Player I; public Vehicle inCar; public Person body; CharacterController cc; float vy, step, holdT; public Vector3 Pos => inCar ? inCar.transform.position : transform.position; public bool locked; public Vehicle nearCar; public float busy; bool lights = false; Light hl1, hl2, amber; float hornT; AudioSource horn; float turnHint; Vector3 lastSafe; float safeT; public float heldBrake;
        TowTruck T => TowTruck.Cur; public bool InTruck => inCar && T && inCar == T.v;

        public static Player Make(Vector3 p, float yaw)
        {
            var b = Person.Spawn("joe", p, yaw); b.scripted = true; b.enabled = false; var me = I = b.gameObject.AddComponent<Player>(); me.body = b; me.cc = b.gameObject.AddComponent<CharacterController>(); me.cc.height = 1.75f; me.cc.radius = .30f; me.cc.center = new Vector3(0, .92f, 0); me.cc.stepOffset = .42f; me.cc.slopeLimit = 58; me.cc.skinWidth = .04f;
            me.hl1 = Beam(); me.hl2 = Beam(); me.amber = new GameObject("amber").AddComponent<Light>(); me.amber.type = LightType.Point; me.amber.range = 22; me.amber.color = new Color(1, .55f, .08f); me.amber.enabled = false; me.horn = b.gameObject.AddComponent<AudioSource>(); me.horn.playOnAwake = false; return me;
        }
        static Light Beam() { var l = new GameObject("headlight").AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 74; l.innerSpotAngle = 22; l.range = 75; l.color = new Color(1, .93f, .80f); l.enabled = false; return l; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; busy -= dt; Hud.Prompt = null; nearCar = null; if (inCar) Drive(dt); else Walk(dt); World.I.focus = Pos; Lights(dt); Rescue(dt);
        }
        // ------------------------------------------------------------------------------------ on foot
        /// Tow truck drivers bounce like everybody else.
        bool Bonked()
        {
            if (locked || busy > 0 || stood) return false; foreach (var o in Vehicle.all)
            {
                if (!o || o.frozen || Mathf.Abs(o.speed) < 4 || (o.Pos - transform.position).sqrMagnitude > 150 || !o.Contains(transform.position + Vector3.up, .3f)) continue; cc.enabled = false; body.speed = 0; body.pose = Pose.Stand; holdT = 0; Hud.Door = null; body.Hit(Vector3.ClampMagnitude(o.transform.forward * o.speed, 12)); CamRig.Shake(.7f); Hud.Toast(Jobs.Fresh("bonk", new[] { "Joe is fine. The headset stayed on.", "The tow truck driver has been towed.", "Walk it off, Joe.", "That one had a blinker on and everything." }), Ui.Yellow); return true;
            }
            return false;
        }
        void Walk(float dt)
        {
            if (body.ragdoll) { var was = transform.position; body.Tumble(dt); if (Physics.Linecast(was + Vector3.up, transform.position + Vector3.up, 1 << Lay.World)) transform.position = new Vector3(was.x, transform.position.y, was.z); if (!body.ragdoll) { cc.enabled = true; vy = -2; } return; } if (Bonked()) return;
            var cr = CamRig.I; var mv = locked || busy > 0 ? Vector2.zero : In.move; var dir = Quaternion.Euler(0, cr.yaw, 0) * new Vector3(mv.x, 0, mv.y); float sp = (transform.position.y < Map.WaterY - .3f ? 2.2f : In.sprint ? 6f : 3.6f) * Mathf.Clamp01(mv.magnitude); if (T != null && T.Held != null) sp *= .82f; bool feet = ground || stood; vy = feet ? -2 : vy - 18 * dt; if (feet && In.jump && !locked && busy <= 0) { vy = 5.4f; Au.Play("whoosh", .2f); }
            cc.Move((dir.normalized * sp + Vector3.up * vy) * dt); ground = cc.isGrounded; if (ground && !feet && vy < -4) Au.At("thud", transform.position, .25f, 1.3f); Squeeze(); if (sp > .1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 620 * dt); body.speed = U.Damp(body.speed, sp, 12, dt); step += body.speed * dt; if (step > 1.05f && (ground || stood)) { step = 0; Au.At("step" + UnityEngine.Random.Range(0, 3), transform.position, .28f); }
            if (busy <= 0) body.pose = T != null && T.Held != null ? Pose.Carry : Pose.Stand; float rd = transform.position.y < Map.WaterY - 1 ? Map.RiverDist(transform.position.x, transform.position.z, out _) : 99; if (rd is > 36 and < 85) { float up = Map.WaterY - 1.45f - transform.position.y; if (up > 0) { cc.Move(Vector3.up * Mathf.Min(up, 3 * dt + .02f)); vy = Mathf.Max(vy, 0); stood = true; } } /* he swims, so a car that has settled deep can still be hooked */ else if (transform.position.y < Map.WaterY - 1.65f) { Au.At("splash", transform.position); Game.I.Splashed(); Warp(Game.I.DryLand(transform.position), 0); }
            if (locked) { holdT = 0; return; } if (T && In.lever != 0 && U.FlatDist(T.transform.position, transform.position) < 16) T.Lever(In.lever, dt); if (T) { Cable(dt); if (In.boomEl != 0 || In.boomYaw != 0 || In.boomExt != 0) T.Boom(In.boomEl, In.boomYaw, In.boomExt, dt); }
            Interact(dt);
        }
        /// Vehicles do not feel Joe at all (a person in the works can launch a truck), so he makes room for them himself.
        CapsuleCollider shape; readonly Collider[] near_ = new Collider[24]; bool stood, ground; void Squeeze()
        {
            if (!shape) { var g = new GameObject("joe shape") { layer = Lay.Fx }; shape = g.AddComponent<CapsuleCollider>(); shape.isTrigger = true; shape.height = cc.height; shape.radius = cc.radius + .03f; g.transform.position = Vector3.down * 900; }
            stood = false; for (int pass = 0; pass < 3; pass++)
            {
                var c = transform.position + cc.center; float h = cc.height / 2 - cc.radius; int n = Physics.OverlapCapsuleNonAlloc(c + Vector3.up * h, c - Vector3.up * h, cc.radius + .03f, near_, 1 << Lay.Vehicle | 1 << Lay.Deck, QueryTriggerInteraction.Ignore); bool any = false;
                for (int i = 0; i < n; i++) { var o = near_[i]; if (!o.attachedRigidbody || !Physics.ComputePenetration(shape, transform.position + cc.center, Quaternion.identity, o, o.transform.position, o.transform.rotation, out var d, out float m) || m < .002f) continue; if (d.y > .6f && m < .4f) stood = true; else { if (Mathf.Abs(d.y) > .6f) d = (transform.position - o.bounds.center).Flat(); d.y = 0; if (d.sqrMagnitude < .01f) d = (transform.position - o.bounds.center).Flat().normalized; d = d.normalized; } if (m > .25f && d.y < .5f && o.attachedRigidbody.TryGetComponent<Vehicle>(out var car)) { var l = car.transform.InverseTransformPoint(transform.position) - car.center; d = (car.half.x - Mathf.Abs(l.x) < car.half.z - Mathf.Abs(l.z) ? car.transform.right * (l.x < 0 ? -1 : 1) : car.transform.forward * (l.z < 0 ? -1 : 1)).Flat().normalized; } var mv = d * Mathf.Min(m, .35f); if (m > .25f && d.y < .5f && !Physics.Raycast(c, d, m + cc.radius, 1 << Lay.World)) { cc.enabled = false; transform.position += mv; cc.enabled = true; break; } else cc.Move(mv); any = true; }
                if (!any) break;
            }
        }
        void Cable(float dt) { if (In.winch != 0) T.Winch(In.winch, dt); if (In.Down(Act.Line) && T.lines.Count > 1) { T.sel = (T.sel + 1) % (T.lines.Count + 1); Au.Play("click"); Hud.Toast(T.sel == 0 ? "Left cable" : T.sel == 1 ? "Right cable" : "Both cables", Ui.Yellow); } }
        /// Pull points on a vehicle: nose, tail, and the high roof edge if it is not on its wheels.
        public static List<(string n, Vector3 lp)> Points(Vehicle o)
        {
            var l = new List<(string, Vector3)>(); if (o.hookF) l.Add(("front", o.transform.InverseTransformPoint(o.hookF.position))); if (o.hookR) l.Add(("rear", o.transform.InverseTransformPoint(o.hookR.position))); float ry = o.transform.right.y; bool down = o.transform.up.y < .72f;
            if (down) { float side = ry > 0 ? 1 : -1; bool inv = o.transform.up.y < -.5f; float y = inv ? .45f : o.center.y + o.half.y * .92f; float z = o.half.z * .5f; foreach (var sd in inv ? new[] { -1f, 1f } : new[] { side }) { l.Add(("roof strap, front", new Vector3(o.center.x + sd * o.half.x * .96f, y, o.center.z + z))); l.Add(("roof strap, rear", new Vector3(o.center.x + sd * o.half.x * .96f, y, o.center.z - z))); } }
            else { l.Add(("lifting strap, front", new Vector3(0, o.Top(o.center.z + o.half.z * .4f), o.center.z + o.half.z * .4f))); l.Add(("lifting strap, rear", new Vector3(0, o.Top(o.center.z - o.half.z * .4f), o.center.z - o.half.z * .4f))); }
            return l;
        }
        void Interact(float dt)
        {
            string label = null; Action act = null; float best = 1e9f; float hold = 0; Spot spot = null; var p = transform.position + transform.forward * .4f; void Try(float d, float max, string l, Action a, float h = 0, Spot s = null) { if (d < max && d / max < best) { best = d / max; label = l; act = a; hold = h; spot = s; } }
            var held = T ? T.Held : null; if (held != null)
            {
                foreach (var o in Vehicle.all) { if (o == T.v || o == T.trailer || o.kinematicAI || o.frozen || U.FlatDist(o.Pos, p) > o.half.magnitude + 3.5f) continue; foreach (var (n, lp) in Points(o)) { if (n.StartsWith("lifting") && !T.def.crane) continue; var w = o.transform.TransformPoint(lp); float d = U.FlatDist(w, p); if (Mathf.Abs(w.y - transform.position.y) > 5.5f) continue; var oo = o; var l2 = lp; var nn = n; Try(d, 2.3f, $"Hook up: {n}", () => { T.Attach(held, oo, l2, nn); if (T.lines.Count > 1 && T.lines.TrueForAll(x => x.load == oo)) { T.sel = T.lines.Count; Hud.Toast("Both cables", Ui.Yellow); } body.pose = Pose.Crouch; busy = .45f; Game.I.Event("attach"); }); } }
                foreach (var a in Anchors) Try(U.FlatDist(a.p, p), 2.4f, a.label, () => a.act(held)); if (label == null) { label = "Put the hook back"; act = () => T.Detach(held); if (Mathf.Min(U.FlatDist(T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear)), p), U.FlatDist(held.src.position, p)) > 4) { label = "Put the hook back (hold)"; hold = .7f; } }     /* one early tap used to throw it all the way home */
            }
            else
            {
                if (T) { foreach (var l in T.lines) { if (l.Attached) { var ll = l; Try(U.FlatDist(l.End, p), 1.9f, "Unhook the cable", () => { T.Detach(ll); Game.I.Event("detach"); }); } } if (T.def.pull > 0 && T.lines.Count > 0) { var free = T.lines.Find(l => !l.Attached); if (free != null) { var back = T.transform.TransformPoint(new Vector3(0, 0, T.v.Rear + .1f)); if (T.def.rig == Rig.Deck) back = T.lines[0].src.position; float d = Mathf.Min(U.FlatDist(back, p), U.FlatDist(T.transform.TransformPoint(new Vector3(1.2f, 0, T.v.Rear + 1)), p), U.FlatDist(T.transform.TransformPoint(new Vector3(-1.2f, 0, T.v.Rear + 1)), p)); if (T.def.rig != Rig.Trailer) Try(d, T.def.cls >= 3 ? 3.0f : 2.5f, T.lines.Count > 1 ? $"Grab the winch hook ({(T.lines.IndexOf(free) == 0 ? "left" : "right")})" : "Grab the winch hook", () => { T.sel = T.lines.IndexOf(free); T.Grab(body.handR); Game.I.Event("grab"); }); } }
                    var od = T.OnDeck(out bool ok); if (od && ok) Try(U.FlatDist(od.Pos, p), 4.2f, "Strap it down", () => { T.Strap(); body.pose = Pose.Crouch; busy = .8f; }); foreach (var s in T.strapped) { var ss = s; Try(U.FlatDist(s.Pos, p), 3.2f, "Undo the straps", () => { T.Unstrap(ss); busy = .4f; }, .5f); }
                    if (T.load && !T.strapBonus) Try(U.FlatDist(T.HitchPos, p), 2.4f, "Safety chains and lights (+tip)", () => { T.strapBonus = true; body.pose = Pose.Crouch; busy = .9f; Au.At("chain", T.HitchPos); Au.At("ratchet", T.HitchPos); Hud.Toast("Chained up. Now it can only leave if it takes you with it.", Ui.Green); }, .6f); }
                foreach (var s in Spot.all) if (s.when == null || s.when()) { var ss = s; if (Mathf.Abs(s.P.y - transform.position.y) < 4) Try(U.FlatDist(s.P, p) * .8f, s.r, s.label, s.act, s.hold, s); }
                foreach (var q in Person.all) if (q.onTalk != null && !q.ragdoll) { var qq = q; Try(U.FlatDist(q.transform.position, p), 2.3f, q.prompt ?? "Talk to " + Cast.Name(q.id), () => { qq.Face(transform.position); qq.onTalk(); }); }
            }
            // the door
            Vehicle car = null; float cd = 2.6f; foreach (var o in Vehicle.all) if ((T && o == T.v || o.enterable) && !o.frozen && !(T && T.load == o)) { var dp = o.door ? o.door.position : o.transform.position; float d = Mathf.Min(U.FlatDist(dp, p), U.FlatDist(o.transform.TransformPoint(new Vector3(o.half.x + .5f, 0, o.transform.InverseTransformPoint(dp).z)), p)); if (d < cd) { cd = d; car = o; } } nearCar = car; if (car) { if (In.Down(Act.Enter)) { if (held != null) T.Detach(held); Enter(car); return; } Hud.Door = T && car == T.v ? "Get in" : "Drive it"; } else Hud.Door = null;
            if (label != null) { Hud.Prompt = label; Hud.PromptHold = hold > 0 ? holdT / hold : -1; if (hold > 0) { if (In.Held(Act.Use)) { holdT += dt; body.pose = spot?.pose ?? Pose.Crouch; if (spot?.sfx != null && Mathf.Repeat(holdT, .5f) < dt) Au.At(spot.sfx, transform.position, .5f); if (holdT >= hold) { holdT = 0; In.Swallow(); act(); } } else holdT = Mathf.Max(0, holdT - dt * 2); } else if (In.Down(Act.Use)) { holdT = 0; act(); } } else holdT = 0;
        }
        public static readonly List<(Vector3 p, string label, Action<Line> act)> Anchors = new();

        // ------------------------------------------------------------------------------------ in a vehicle
        public void Enter(Vehicle v, bool quiet = false)
        {
            body.Settle(); inCar = v; cc.enabled = false; body.pose = Pose.Sit; body.speed = 0; var s = v.seat; if (s) v.Sit(transform, s); else { transform.SetParent(v.transform, false); transform.localPosition = Vector3.zero; transform.rotation = v.transform.rotation; } body.Show(s); v.driven = true; v.Engine(true); v.handbrake = false; CamRig.I.vehicle = v; if (!quiet) { Au.At("door_shut", v.transform.position, .6f); } Au.I.muffled = false; if (T && v == T.v && Au.I.Station != 5 && !quiet) Au.Play("radio_on", .3f); Hud.Door = null;
        }
        public void Exit(bool force = false)
        {
            if (!inCar || !force && Mathf.Abs(inCar.speed) > 3) return; var v = inCar; v.driven = false; v.throttle = v.steer = 0; v.brake = 0; v.handbrake = true; if (!(T && v == T.v)) v.Engine(false); var side = v.door ? v.door.position - v.transform.right * .75f : v.transform.position - v.transform.right * (v.half.x + .8f); if (Physics.CheckSphere(side + Vector3.up, .35f, 1 << Lay.World | 1 << Lay.Vehicle)) side = v.transform.position + v.transform.right * (v.half.x + .8f); side.y = Person.Floor(side + Vector3.up) + .1f; inCar = null; transform.SetParent(null, true); transform.SetPositionAndRotation(side, Quaternion.Euler(0, v.transform.eulerAngles.y, 0)); transform.localScale = Vector3.one; cc.enabled = true; body.pose = Pose.Stand; body.wheel = null; body.Show(true); CamRig.I.vehicle = null; CamRig.I.yaw = v.transform.eulerAngles.y + (T && v == T.v ? 180 : 0); CamRig.I.pitch = 16; Au.At("door_open", v.transform.position, .6f); Au.I.muffled = true; Physics.SyncTransforms(); left = v;
        }
        public Vehicle left;
        public void Warp(Vector3 p, float yaw) { if (inCar) { if (T && inCar == T.v) T.Reset(p + Vector3.up * .4f, yaw); else inCar.Teleport(p + Vector3.up * .4f, Quaternion.Euler(0, yaw, 0)); } else { body.Settle(); cc.enabled = false; transform.SetPositionAndRotation(p + Vector3.up * .1f, Quaternion.Euler(0, yaw, 0)); cc.enabled = true; } CamRig.I.Behind(yaw); World.I.focus = p; World.I.Stream(); }
        void Drive(float dt)
        {
            var v = inCar; if (!v) { inCar = null; return; } float m = locked ? 0 : In.move.y; v.steer = locked ? 0 : In.move.x; body.turned = v.steerAng * 2; bool br = In.brake || locked; float sp = v.speed; if (m > 0) { if (sp < -.8f) { v.brake = m; v.throttle = 0; } else { v.brake = 0; v.throttle = m; } } else if (m < 0) { if (sp > .8f) { v.brake = -m; v.throttle = 0; } else { v.brake = 0; v.throttle = m * .75f; } } else { v.throttle = 0; v.brake = Mathf.Abs(sp) < 1.2f ? 1 : 0; } if (locked) { v.brake = 1; v.throttle = 0; }
            // backing up to a car with hands off the wheel: the truck drifts into line by itself
            if (T && v == T.v && T.def.rig == Rig.Lift && !T.load && m < 0 && sp > -4 && Mathf.Abs(v.steer) < .12f && !locked) { var o = T.Near(out bool fr, out var dl, 11); if (o && !o.kinematicAI && Mathf.Abs(dl.x) < 2.6f) { float he = Vector3.SignedAngle(v.transform.forward.Flat(), (fr ? o.transform.forward : -o.transform.forward).Flat(), Vector3.up); if (Mathf.Abs(he) < 40) v.steer = Mathf.Clamp(dl.x * .8f - he * .08f, -.8f, .8f); } }
            // and it eases up to the bumper, so nobody has to be gentle with a trigger
            if (T && v == T.v && T.def.rig == Rig.Lift && !T.load && m < 0 && sp < 0 && !locked) { var o = T.Near(out _, out var gp, 11); if (o && !o.kinematicAI && Mathf.Abs(gp.x) < 2.6f && -sp > .9f + Mathf.Max(0, -gp.z - 1) * .6f) { v.throttle = 0; v.brake = .6f; } }
            bool set = v.handbrake; v.handbrake = br && !locked || Mathf.Abs(sp) < .35f && m == 0; if (!set && v.handbrake && v.def.cls >= 2 && Mathf.Abs(sp) < 1 && Time.time > hiss) { hiss = Time.time + 4; Au.At("airbrake", v.transform.position, .4f); } if (T && v == T.v) { if (T.trailer) T.trailer.brake = v.brake; if (T.load) T.load.brake = v.brake * .5f; } v.blink = Mathf.Abs(v.steerAng) > 14 && Mathf.Abs(sp) < 9 ? (v.steerAng > 0 ? 1 : -1) : 0; if (T && v == T.v && T.v.strobe && Mathf.Abs(sp) < 1) v.blink = 2;
            if (In.Down(Act.Enter)) { if (Mathf.Abs(v.speed) < 3) { Exit(); return; } else Hud.Toast("Maybe stop first.", Ui.Yellow); } if (In.Down(Act.Lights)) { lights = !lights; Au.Play("click", .5f); } if (In.Down(Act.Beacon)) { v.strobe = !v.strobe; Au.Play("click", .5f); if (v.strobe) Game.I.Event("beacon"); } if (In.Down(Act.Camera)) CamRig.I.mode = (CamRig.I.mode + 1) % 3; if (In.Down(Act.Radio)) { Au.I.Station++; Au.Play(Au.I.Station == 5 ? "radio_off" : "radio_on", .5f); Hud.Toast(Au.Stations[Au.I.Station].name + "\n<size=18>" + Au.Stations[Au.I.Station].tag + "</size>", Ui.Blue); }
            if (T && v == T.v)
            {
                if (In.lever != 0) T.Lever(In.lever, dt); Cable(dt); if (In.boomEl != 0 || In.boomYaw != 0 || In.boomExt != 0) T.Boom(In.boomEl, In.boomYaw, In.boomExt, dt); string label = null; Action act = null;
                if (Mathf.Abs(sp) < 1.2f) { if (T.load) { bool busy_ = Talk.I.Speaking && !(Dispatch.I.cur?.marker is Vector3 mk && U.FlatDist(mk, v.transform.position) < 22); if (Time.time - T.hookT > 1.2f && !busy_) label = "Drop the load";     /* while somebody is talking, the button is for hurrying them up */ act = () => T.Unhook(); } else if (T.CanHook(out var o, out bool fr) && !(o == T.was && Talk.I.Speaking)) { label = $"Hook up the {(fr ? "front" : "rear")} end"; act = () => T.Hook(); } else if (T.OnDeck(out bool ok) && ok) { label = "Strap it down"; act = () => T.Strap(); } else if (T.strapped.Count > 0 && T.def.rig == Rig.Deck && T.deckT > .9f) { label = "Undo the straps"; act = () => T.Unstrap(T.strapped[0]); } }
                foreach (var s in Spot.all) if (s.fromTruck && (s.when == null || s.when()) && U.FlatDist(s.P, v.transform.position) < s.r + 4 && Mathf.Abs(sp) < 4) { label = s.label; act = s.act; } Hud.Prompt = label; Hud.PromptHold = -1; if (label != null && In.Down(Act.Use) && !locked && !In.uiMode) act();
            }
            else { foreach (var s in Spot.all) if (s.fromTruck && (s.when == null || s.when()) && U.FlatDist(s.P, v.transform.position) < s.r + 3) { Hud.Prompt = s.label; if (In.Down(Act.Use)) { s.act(); break; } } if (T && T.def.rig == Rig.Trailer && T.OnDeck(out bool k) == v && k && Mathf.Abs(sp) < 1.5f) { Hud.Prompt = "Park it here and strap it"; if (In.Down(Act.Use)) { Exit(true); T.Strap(); } } }
            if (inCar != v) return; Horn(dt); v.head = lights || Sky.I.night > .4f || Sky.I.rain > .3f; Save.D.meters += Mathf.Abs(sp) * dt; if (v.Upright && Mathf.Abs(sp) < 14 && Mathf.Abs(sp) > 1 && v.wheels.TrueForAll(w => w.grounded || w.off)) { }
        }
        void Horn(float dt)
        {
            int h = InTruck ? Save.Truck(T.def.id)?.horn ?? 0 : 0; string n = h switch { 1 => "horn_air", 2 => "horn_cucaracha", 3 => "horn_goose", 4 => "moo", 5 => "siren_tornado", 6 => "horn_air", _ => inCar.def.cls >= 3 ? "horn_air" : "horn_small" }; if (In.horn && !locked) { if (!horn.isPlaying) { horn.clip = Lib.Clip(n); horn.volume = (h == 5 ? .5f : .7f) * Au.sfx; horn.pitch = h == 6 ? .55f : 1; horn.Play(); if (h == 6) CamRig.Shake(.5f); Save.D.honks++; Game.I.Honk(inCar.transform.position, h); } } else if (horn.isPlaying && (h == 5 || h == 0 && inCar.def.cls < 3)) horn.Stop();
        }
        void Lights(float dt)
        {
            var v = inCar ? inCar : T ? T.v : null; bool on = v && v.head && v.engineOn; bool dark = Sky.I.night > .25f || Sky.I.rain > .4f, lite = Gfx.Cur.lite; hl1.enabled = hl2.enabled = on && dark && !lite; Lite.Beam(on && dark && lite ? v.transform.TransformPoint(new Vector3(0, .95f, v.Front - .4f)) : default, on && dark && lite ? v.transform.rotation * Quaternion.Euler(3, 0, 0) : Quaternion.identity, on && dark && lite ? Mathf.Clamp01(Sky.I.night + Sky.I.rain * .3f) : 0); if (on && !lite) for (int i = 0; i < 2; i++) { var l = i == 0 ? hl1 : hl2; l.transform.SetPositionAndRotation(v.transform.TransformPoint(new Vector3((i == 0 ? -1 : 1) * v.half.x * .7f, .95f, v.Front + .15f)), v.transform.rotation * Quaternion.Euler(2.5f, 0, 0)); l.intensity = 420 * Mathf.Clamp01(Sky.I.night + Sky.I.rain * .3f); if (Game.Mobile && i == 1) l.enabled = false; }
            bool st = T && T.v.strobe; bool glow = st && (Sky.I.night > .2f || Sky.I.rain > .3f); amber.enabled = glow && !lite; if (lite) Lite.Beacon(st ? T.transform.TransformPoint(new Vector3(Mathf.Sin(Time.time * 7) * .8f, T.v.center.y + T.v.half.y + .4f, 0)) : default, glow ? Mathf.Repeat(Time.time * 2.2f, .5f) < .25f ? 1.1f : .22f : 0); else if (st) { amber.transform.position = T.transform.TransformPoint(new Vector3(Mathf.Sin(Time.time * 7) * .8f, T.v.center.y + T.v.half.y + .4f, 0)); amber.intensity = Mathf.Repeat(Time.time * 2.2f, .5f) < .25f ? 60 : 12; }
        }
        float flipT, hiss; void Rescue(float dt)
        {
            var v = inCar; bool roof = v && !v.Upright && v.rb.linearVelocity.magnitude < 1, mud = v && !roof && InTruck && Hud.Prompt == null && !Talk.I.Speaking && (Mathf.Abs(v.throttle) > .3f || flipT > 4) && v.rb.linearVelocity.magnitude < .5f && !T.lines.Exists(l => l.Attached); if (roof || mud) { flipT += dt; if (flipT > (roof ? 2.2f : 4)) { Hud.Prompt = roof ? "Call Uncle Dub to flip you over ($50)" : "Stuck? Call Uncle Dub ($50)"; if (In.Down(Act.Use)) { flipT = 0; Game.I.CallDub(); } } } else flipT = 0; if (Pos.y < -40) Warp(Game.I.DryLand(Pos), 0);
        }
        void LateUpdate() { if (Time.deltaTime <= 0) return; if (!body.ragdoll) body.Animate(Time.deltaTime); }
    }
}
