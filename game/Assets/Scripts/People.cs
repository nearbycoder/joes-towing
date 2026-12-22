using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    public enum Pose { Stand, Sit, Wave, Point, Panic, Phone, Hips, Cheer, Crouch, Carry, Shake, Pump }

    /// Who everyone is: name on the subtitles, voice pitch and favourite colour.
    public static class Cast
    {
        public static readonly Dictionary<string, (string name, float pitch, string col)> All = new()
        {
            ["joe"] = ("Joe", .78f, "#ff5a4d"), ["darlene"] = ("Darlene (Dispatch)", 1.18f, "#ff8ac4"), ["tater"] = ("Tater", 1.32f, "#ff9d3d"), ["rhonda"] = ("Rhonda", .95f, "#c79bff"), ["dub"] = ("Uncle Dub", .70f, "#9fc36a"), ["chad"] = ("Chad Vanderhook, P.E.T.S.", 1.05f, "#5cd0ff"), ["pickle"] = ("Trooper Pickle", .84f, "#d9b36a"), ["gary"] = ("Gary", 1.12f, "#d8c49a"),
            ["cowboy"] = ("Cowboy", .74f, "#e0a45c"), ["lady"] = ("Lady", 1.36f, "#ff9ae0"), ["suit"] = ("Business Guy", 1.0f, "#9fb8d8"), ["kid"] = ("Kid", 1.50f, "#8fe36a"), ["dog"] = ("Biscuit", 1.7f, "#e8c88a"), ["cow"] = ("Cow", .5f, "#ffffff"), ["goose"] = ("Goose", 1.9f, "#cfd8c8"), ["radio"] = ("Radio", 1f, "#ffd23d"), ["you"] = ("Narrator", .9f, "#ffffff"), ["santa"] = ("S. Nicholas", .62f, "#ff4b4b"),
        };
        /// Somebody who would rather not say.
        public static string nick; public static string Name(string id) => id == "cowboy" && nick != null ? nick : All.TryGetValue(id, out var c) ? c.name : id;
    }

    /// A procedurally animated human (or Tater).
    public class Person : MonoBehaviour
    {
        public static readonly List<Person> all = new(); public string id; public Pose pose; public bool talking; public Transform look; public float speed; public Transform handL, handR, head; public Action onTalk; public string prompt; public Func<bool> canTalk; public Vector3? goal; public float goalSpeed = 1.4f; public Action onArrive; public bool scripted, ragdoll, pumped, crowd; public float mood;
        class J { public Transform t; public Quaternion l0, w0; public Vector3 p0; } readonly Dictionary<string, J> j = new(); Transform model, eyes, mouth, jaw; float phase, blink = 2, talkT, open, tumT; Vector3 vel; float swing, yawV; Material mat; Quaternion headQ = Quaternion.identity; float seed; float hipDrop; Lod lod;

        public static Person Spawn(string id, Vector3 p, float yaw)
        {
            var g = new GameObject("person " + id) { layer = Lay.Person }; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<Person>(); double t0 = Bench.Now; q.Init(id); Bench.Took("person", t0); return q;
        }
        void Init(string id)
        {
            all.Add(this); this.id = id; seed = UnityEngine.Random.value * 99; mat = new Material(Lib.world) { renderQueue = 1980 }; mat.SetFloat("_InstTint", -1); model = Lib.Spawn("People/p_" + id, mat, transform).transform; U.SetLayer(model.gameObject, Lay.Person); foreach (var n in new[] { "pelvis", "torso", "head", "armU_L", "armU_R", "armL_L", "armL_R", "legU_L", "legU_R", "legL_L", "legL_R", "foot_L", "foot_R", "eyes", "mouth", "jaw" }) { var t = U.Find(model, n); if (t) j[n] = new J { t = t, l0 = t.localRotation, w0 = Quaternion.Inverse(transform.rotation) * t.rotation, p0 = t.localPosition }; }
            head = j["head"].t; eyes = j.TryGetValue("eyes", out var e) ? e.t : null; mouth = j.TryGetValue("mouth", out var m) ? m.t : null; jaw = j.TryGetValue("jaw", out var jw) ? jw.t : null; handL = U.Find(model, "hand_L"); handR = U.Find(model, "hand_R"); lod = Lod.Add(model.gameObject, 1.8f); lod.keep = id == "joe";
        }
        void OnDestroy() { all.Remove(this); Destroy(mat); }
        void Rot(string n, float x, float y = 0, float z = 0) { if (j.TryGetValue(n, out var q)) q.t.localRotation = q.l0 * (Quaternion.Inverse(q.w0) * Quaternion.Euler(x, y, z) * q.w0); }
        public void Say(float secs) => talkT = Mathf.Max(talkT, secs);
        public void Go(Vector3 p, float sp = 1.5f, Action done = null) { goal = p; goalSpeed = sp; onArrive = done; }
        public void Face(Vector3 p) { var d = (p - transform.position).Flat(); if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 300); }
        /// Cartoon physics: fly, spin, bounce, sit up annoyed.
        public void Hit(Vector3 v) { if (ragdoll) return; ragdoll = true; tumT = 0; vel = v * .75f + Vector3.up * (3 + v.magnitude * .28f); Au.At("boing", transform.position, .8f); goal = null; }
        public static float Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 8, Lay.WalkMask, QueryTriggerInteraction.Ignore) ? h.point.y : Map.Height(p.x, p.z);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (ride) { bool see = !ride.Whole; if (model.gameObject.activeSelf != see) Show(see); if (!see) return; } /* the windows are painted on from this far away */ lod.apart = ragdoll || pose != Pose.Stand; if (ragdoll) { Tumble(dt); return; }
            if (goal is Vector3 g) { var d = (g - transform.position).Flat(); if (d.magnitude < .35f) { goal = null; speed = 0; var a = onArrive; onArrive = null; a?.Invoke(); } else { speed = goalSpeed; Face(g); var p = transform.position + d.normalized * Mathf.Min(speed * dt, d.magnitude); p.y = Floor(p); transform.position = p; } } else if (!scripted) speed = 0;
            if (!lod.Whole) Animate(dt); talkT -= dt;
        }
        float sitU = -86, sitL = 78, sitF;
        /// Bend the knees so the shoes rest on a floor this far under the seat instead of going through it.
        public void Legroom(float room)
        {
            sitU = -86; sitL = 78; sitF = 0; if (!j.TryGetValue("legU_L", out var u) || !j.TryGetValue("legL_L", out var k) || !j.TryGetValue("foot_L", out var f)) return; float sc = Mathf.Max(.01f, transform.lossyScale.y), up = Vector3.Distance(u.t.position, k.t.position) / sc, low = Vector3.Distance(k.t.position, f.t.position) / sc, hip = (u.t.position.y - transform.position.y) / sc - .86f, sole = .13f; room += hip; if (room > up * .07f + low + sole) return;
            for (float a = 2; a <= 42; a += 2) { float c = (room + up * Mathf.Sin(a * Mathf.Deg2Rad) - sole) / low; if (c < .42f && a < 42) continue; float phi = Mathf.Acos(Mathf.Clamp(c, .05f, .99f)) * Mathf.Rad2Deg; sitU = -(90 + a); sitL = 90 + a - phi; sitF = phi - 22; return; }
        }
        public Lod ride; public Transform wheel; public float turned; public void Show(bool on) => model.gameObject.SetActive(on);
        /// Put a hand on something, elbow down and out.
        void Reach(string n, Transform hand, Vector3 to)
        {
            if (!hand || !j.TryGetValue("armU_" + n, out var uj) || !j.TryGetValue("armL_" + n, out var lj)) return; Transform u = uj.t, l = lj.t; float a = Vector3.Distance(u.position, l.position), b = Vector3.Distance(l.position, hand.position); var d = to - u.position; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .01f, (a + b) * .995f); d = d.normalized; float x = (a * a - b * b + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var pole = -transform.up + transform.right * (n == "L" ? -.55f : .55f); pole = (pole - Vector3.Dot(pole, d) * d).normalized; var el = u.position + d * x + pole * y; var end = u.position + d * D;
            u.rotation = Quaternion.FromToRotation(l.position - u.position, el - u.position) * u.rotation; l.rotation = Quaternion.FromToRotation(hand.position - l.position, end - l.position) * l.rotation;
        }
        public void Animate(float dt)
        {
            float s = Mathf.Abs(speed); bool run = s > 3.2f; phase += dt * (run ? 2.1f + s * .9f : s * 3.6f); float w = Mathf.Clamp01(s / 1.2f); swing = U.Damp(swing, w, 10, dt); float t = Time.time + seed; float sn = Mathf.Sin(phase), amp = (run ? 48 : 28) * swing; float bre = Mathf.Sin(t * 1.7f) * 1.2f; hipDrop = 0;
            float lU = sn * amp, rU = -sn * amp, lL = Mathf.Max(0, Mathf.Sin(phase - 1.9f)) * (run ? 85 : 48) * swing, rL = Mathf.Max(0, Mathf.Sin(phase - 1.9f + Mathf.PI)) * (run ? 85 : 48) * swing; float aL = -sn * amp * .8f, aR = sn * amp * .8f, eL = -(run ? 78 : 14) * swing - 8, eR = eL; float lean = run ? 12 * swing : 3 * swing, ty = sn * 6 * swing, tz = 0; float outL = 6, outR = -6; bool talk = talking || talkT > 0;
            switch (pose)
            {
                case Pose.Sit: lU = rU = sitU; lL = rL = sitL; aL = aR = -48; eL = eR = -34; lean = -6; hipDrop = 0; break;
                case Pose.Wave: aR = -165 + Mathf.Sin(t * 9) * 6; eR = -22 + Mathf.Sin(t * 9) * 24; outR = -14; break;
                case Pose.Point: aR = -86; eR = -4; break;
                case Pose.Panic: aL = -160 + Mathf.Sin(t * 13) * 22; aR = -160 - Mathf.Sin(t * 13) * 22; eL = eR = -40; tz = Mathf.Sin(t * 7) * 6; break;
                case Pose.Phone: aR = -52; eR = -128; outR = -20; aL += -20; eL = -70; break;
                case Pose.Hips: aL = aR = 24; eL = eR = -72; outL = 44; outR = -44; break;
                case Pose.Cheer: aL = aR = -168 + Mathf.Abs(Mathf.Sin(t * 6)) * 14; eL = eR = -12; outL = 16; outR = -16; hipDrop = -Mathf.Abs(Mathf.Sin(t * 6)) * .12f; break;
                case Pose.Crouch: lU = -96; rU = -30; lL = 112; rL = 98; lean = 26; aL = aR = -58 + Mathf.Sin(t * 8) * 6; eL = eR = -46; hipDrop = .42f; break;
                case Pose.Carry: aR = -48; eR = -34; break;
                case Pose.Pump: aR = -122 + Mathf.Sin(t * 7) * 24; eR = -88; outR = -30; break;
                case Pose.Shake: aR = -120; eR = -60 + Mathf.Sin(t * 14) * 30; break;
                default: if (talk && s < .3f) { aR = -28 + Mathf.Sin(t * 3.1f) * 18; eR = -62 + Mathf.Sin(t * 4.3f + 1) * 24; aL = -10 + Mathf.Sin(t * 2.3f + 2) * 9; eL = -34 + Mathf.Sin(t * 3.7f) * 16; tz = Mathf.Sin(t * 2.1f) * 2; } break;
            }
            Rot("legU_L", lU); Rot("legU_R", rU); Rot("legL_L", lL); Rot("legL_R", rL); Rot("foot_L", pose == Pose.Crouch ? 0 : pose == Pose.Sit && sitF != 0 ? sitF : -lU * .15f); Rot("foot_R", pose == Pose.Sit && sitF != 0 ? sitF : -rU * .15f); Rot("armU_L", aL + bre, 0, -outL); Rot("armU_R", aR + bre, 0, -outR); Rot("armL_L", eL); Rot("armL_R", eR); Rot("torso", lean + bre * .5f, ty, tz); Rot("pelvis", 0, -ty * .6f, 0);
            var pv = j["pelvis"]; float bob = Mathf.Abs(Mathf.Cos(phase)) * (run ? .07f : .025f) * swing; pv.t.localPosition = pv.p0; pv.t.position += transform.up * (bob - hipDrop);
            if (wheel && pose == Pose.Sit) { float q = transform.lossyScale.y * .17f; var at = wheel.position + transform.up * q * .35f - transform.forward * q * .3f; float r = Mathf.Clamp(turned, -32, 32) * Mathf.Deg2Rad; var hx = transform.right * (Mathf.Cos(r) * q); var hy = transform.up * (Mathf.Sin(r) * q * .9f); Reach("L", handL, at - hx + hy); Reach("R", handR, at + hx - hy); }
            // head: look at things, nod while talking
            var want = Quaternion.identity; if (look) { var d = transform.InverseTransformDirection(look.position - head.position); var e = Quaternion.LookRotation(d).eulerAngles; float yy = Mathf.DeltaAngle(0, e.y), xx = Mathf.DeltaAngle(0, e.x); if (Mathf.Abs(yy) < 100) want = Quaternion.Euler(Mathf.Clamp(xx, -28, 28), Mathf.Clamp(yy, -62, 62), 0); }
            if (talk) want *= Quaternion.Euler(Mathf.Sin(t * 7.3f) * 4, Mathf.Sin(t * 3.7f) * 5, Mathf.Sin(t * 2.9f) * 4); headQ = Quaternion.Slerp(headQ, want, 1 - Mathf.Exp(-7 * dt)); var h = headQ.eulerAngles; Rot("head", Mathf.DeltaAngle(0, h.x) - lean * .6f, Mathf.DeltaAngle(0, h.y) - ty, Mathf.DeltaAngle(0, h.z));
            float gab = talking ? Au.Gab : -1; open = gab >= 0 ? U.Damp(open, gab, 30, dt) : U.Damp(open, talk ? .35f + .65f * Mathf.Abs(Mathf.Sin(t * 11.7f) * Mathf.Sin(t * 5.1f + 1)) : 0, 22, dt); if (mouth) mouth.localScale = new Vector3(1, 1, 1) + (Vector3)(Quaternion.Inverse(j["mouth"].w0) * Vector3.up).Abs() * open * 1.5f; Rot("jaw", open * 9);
            blink -= dt; if (blink < -.1f) blink = UnityEngine.Random.Range(1.6f, 5); if (eyes) eyes.localScale = blink < 0 ? Vector3.one - (Quaternion.Inverse(j["eyes"].w0) * Vector3.up).Abs() * .86f : Vector3.one;
        }
        /// Whatever he was in the middle of, he is standing up now.
        public void Settle() { ragdoll = false; if (model) model.localRotation = Quaternion.identity; }
        internal void Tumble(float dt)
        {
            tumT += dt; vel += Vector3.down * 16 * dt; var p = transform.position + vel * dt; float f = Floor(p) + .15f; if (p.y < f && vel.y < 0) { p.y = f; if (vel.y < -4) Au.At("thud", p, .6f); vel = new Vector3(vel.x * .6f, -vel.y * .32f, vel.z * .6f); } transform.position = p; float sp = vel.magnitude; if (sp > .7f) model.Rotate(sp * 70 * dt, 40 * dt * sp, 0, Space.Self); Rot("armU_L", -150 + Mathf.Sin(tumT * 17) * 40); Rot("armU_R", -150 + Mathf.Cos(tumT * 15) * 40); Rot("legU_L", Mathf.Sin(tumT * 13) * 50); Rot("legU_R", Mathf.Cos(tumT * 14) * 50);
            if (tumT > 1.6f && sp < 1.2f || tumT > 6) { model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.identity, dt * 6); if (Quaternion.Angle(model.localRotation, Quaternion.identity) < 4) { model.localRotation = Quaternion.identity; ragdoll = false; transform.position = new Vector3(p.x, f - .15f, p.z); getUp?.Invoke(); } }
        }
        public Action getUp;
    }
    static class VExt { public static Vector3 Abs(this Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    /// Dogs, cows and the geese that own LaFortune Park.
    public class Critter : MonoBehaviour
    {
        public static readonly List<Critter> all = new(); public string id; public Vector3? goal; public float sp, scare; public bool chase, freed; readonly Transform[] leg = new Transform[4]; readonly Quaternion[] l0 = new Quaternion[4], w0 = new Quaternion[4]; Transform head, tail; Quaternion h0, hw, t0, tw; float phase, think, noise, vy; public float R => id == "cow" ? 1.1f : .4f; Material mat; public Vector3 home; public float roam = 6; public Transform follow; Vector3 fling; float air;
        public static Critter Spawn(string id, Vector3 p) { var g = new GameObject("critter " + id) { layer = Lay.Person }; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, UnityEngine.Random.value * 360, 0)); var c = g.AddComponent<Critter>(); c.id = id; c.Init(); return c; }
        void Init()
        {
            all.Add(this); home = transform.position; mat = new Material(Lib.world); mat.SetFloat("_InstTint", -1); var m = Lib.Spawn("People/a_" + id, mat, transform).transform; for (int i = 0; i < 4; i++) { leg[i] = U.Find(m, "leg" + i); if (leg[i]) { l0[i] = leg[i].localRotation; w0[i] = Quaternion.Inverse(transform.rotation) * leg[i].rotation; } } head = U.Find(m, "head"); h0 = head.localRotation; hw = Quaternion.Inverse(transform.rotation) * head.rotation; tail = U.Find(m, "tail"); Lod.Add(m.gameObject, 1.6f); if (tail) { t0 = tail.localRotation; tw = Quaternion.Inverse(transform.rotation) * tail.rotation; } noise = UnityEngine.Random.Range(2, 12);
            U.SetLayer(g: gameObject, Lay.Person); if (id == "cow") { var b = gameObject.AddComponent<CapsuleCollider>(); b.direction = 2; b.height = 2.3f; b.radius = .45f; b.center = new Vector3(0, 1, 0); b.isTrigger = true; }
        }
        void OnDestroy() { all.Remove(this); Destroy(mat); }
        public void Scare(Vector3 from, float amt = 1) { scare = Mathf.Max(scare, amt * 3); var d = (transform.position - from).Flat().normalized; goal = transform.position + d * 10 + UnityEngine.Random.insideUnitSphere.Flat() * 2; if (Time.time > shout) { shout = Time.time + UnityEngine.Random.Range(1.2f, 3.2f); if (UnityEngine.Random.value < .6f) Noise(); } } float shout;
        public void Noise() { Au.At(id == "cow" ? "moo" : id == "dog" ? "bark" : "goose", transform.position, .8f); noise = UnityEngine.Random.Range(5, 18); }
        public bool Fling(Vector3 v) { if (air > 0) return false; fling = v * .6f + Vector3.up * (4 + v.magnitude * .2f); air = .01f; Noise(); Au.At("boing", transform.position); return true; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (air > 0) { air += dt; fling += Vector3.down * 14 * dt; var q = transform.position + fling * dt; float fl = Person.Floor(q); if (q.y < fl && fling.y < 0) { q.y = fl; air = 0; Au.At("thud", q); transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); } else transform.Rotate(260 * dt, 90 * dt, 0); transform.position = q; return; }
            scare -= dt; think -= dt; noise -= dt; if (noise < 0) Noise(); if (follow) { var d = follow.position - transform.position; if (d.Flat().magnitude > (chase ? .9f : 2.6f)) goal = follow.position - d.Flat().normalized * (chase ? .6f : 2); else goal = null; } else if (goal == null && think < 0) { think = UnityEngine.Random.Range(3, 9); if (roam > 0) goal = home + UnityEngine.Random.insideUnitSphere.Flat() * roam; }
            float want = 0; if (goal is Vector3 g) { var d = (g - transform.position).Flat(); if (d.magnitude < .5f) goal = null; else { want = scare > 0 ? (id == "cow" ? 4.2f : 5) : follow ? Mathf.Clamp(d.magnitude * 1.4f, 1.2f, id == "goose" ? 5.6f : 8) : id == "cow" ? .9f : 1.3f; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), dt * (id == "cow" ? 130 : 300)); } }
            sp = U.Damp(sp, want, 5, dt); var p = transform.position + transform.forward * sp * dt; p.y = U.Damp(transform.position.y, Person.Floor(p), 14, dt); transform.position = p; phase += dt * sp * (id == "cow" ? 3.2f : 6.5f); float a = Mathf.Clamp01(sp / 1.2f) * 32; for (int i = 0; i < 4; i++) if (leg[i]) R_(leg[i], l0[i], w0[i], Mathf.Sin(phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * a, 0, 0);
            float t = Time.time; R_(head, h0, hw, id == "cow" && sp < .3f ? 22 + Mathf.Sin(t * .7f + home.x) * 22 : Mathf.Sin(phase) * 5, Mathf.Sin(t * .6f + home.z) * 16, 0); if (tail) R_(tail, t0, tw, 0, Mathf.Sin(t * (id == "dog" ? 16 : 3)) * (id == "dog" ? 34 : 18), 0);
        }
        void R_(Transform t, Quaternion l, Quaternion w, float x, float y, float z) => t.localRotation = l * (Quaternion.Inverse(w) * Quaternion.Euler(x, y, z) * w);
    }
}
