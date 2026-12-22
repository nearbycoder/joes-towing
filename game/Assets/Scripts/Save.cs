using System;
using System.Collections.Generic;
using UnityEngine;

namespace JoesTowing
{
    [Serializable] public class OwnedTruck { public string id; public int color; public int engine, winch, tires, brakes, horn, chrome; public float damage; }
    [Serializable] public class Hire { public string id; public int jobs; public float t; public long earned; }
    [Serializable]
    public class SaveData
    {
        public int version = 1; public long money = 85, earned; public int xp, station, story, day = 1, jobs, crashes, garys, snaps, flips, hydrants, honks, tows, beat, lost, chads, daily, clean, cleanBest; public float hour = 7.5f, meters, time; public string truck = "truck_regret"; public List<OwnedTruck> trucks = new() { new OwnedTruck { id = "truck_regret" } }; public List<string> yard = new(), flags = new(); public List<int> hubcaps = new(); public List<Hire> crew = new();
        public bool blur = true; public float sens = 1, sfx = .9f, music = .55f, voice = .9f; public bool invert, mph = true, christmas; public int quality = -1, gfx = -1, gfxAuto = -1; public int keys = -1; public bool fps120, showFps; public List<string> seen = new();
    }
    /// One save slot, stored as JSON in PlayerPrefs so it works everywhere, browsers included.
    public static class Save
    {
        public static SaveData D = new() { version = 2 }; public static bool off; const string K = "joes-towing-save";
        public static bool Exists => !off && PlayerPrefs.HasKey(K);
        public static void Load() { if (Exists) try { D = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(K)) ?? new SaveData { version = 2 }; if (D.version < 2) { if (D.story is 9 or 10) D.story--; D.version = 2; } /* the cake moved behind two easier calls */ } catch { D = new SaveData { version = 2 }; } Au.sfx = D.sfx; Au.music = D.music; Au.voice = D.voice; }
        public static void Write() { if (off) return; if (Sky.I && Game.I && Game.I.playing) D.hour = Sky.I.hour; PlayerPrefs.SetString(K, JsonUtility.ToJson(D)); PlayerPrefs.Save(); }
        public static void Wipe() { var o = D; D = new SaveData { version = 2, sens = o.sens, sfx = o.sfx, music = o.music, voice = o.voice, invert = o.invert, gfx = o.gfx, gfxAuto = o.gfxAuto, fps120 = o.fps120, keys = o.keys, showFps = o.showFps, mph = o.mph, christmas = o.christmas }; Write(); }
        public static OwnedTruck Truck(string id) => D.trucks.Find(t => t.id == id); public static bool Flag(string f) => D.flags.Contains(f); public static void Set(string f) { if (!Flag(f)) D.flags.Add(f); } public static bool Yard(string f) => D.yard.Contains(f);
        /// Santa breaks down once a year.
        public static string Xmas => "sleigh" + DateTime.Now.AddDays(-7).Year;
        // ---- level curve: quick at first, then it wants a relationship
        public static int XpFor(int lvl) => lvl <= 1 ? 0 : Mathf.RoundToInt(90 * Mathf.Pow(lvl - 1, 1.75f)); public static int Level { get { int l = 1; while (l < 40 && D.xp >= XpFor(l + 1)) l++; return l; } }
        static readonly string[] Titles = { "Guy With A Truck", "Hook Enthusiast", "Curb Whisperer", "Pothole Sommelier", "Licensed Dragger", "Chain Of Command", "Flatbed Romantic", "Duke Of Diesel", "Baron Of The Boom", "Captain Of The Shoulder", "Lord Of The Lien", "Sheriff Of Shiftville", "Winch Wizard", "Heavy Duty Heartthrob", "Rollover Royalty", "The 918 Himself", "Mayor Of Mayhem", "Rotator Rockstar", "Legend Of The IDL", "Patron Saint Of Potholes", "Duke Of The Divider", "Emperor Of The Exit Ramp", "Minister Of Mud", "Secretary Of Straps", "Admiral Of The Arkansas", "Bishop Of Broken Axles", "Commissioner Of Cones", "Ambassador To The Geese", "Professor Of Pull", "Chief Justice Of Jackknives", "Archduke Of Asphalt", "Grand Marshal Of The Median", "Keeper Of The Good Chain", "The Reason Chad Cries", "Gary's Emergency Contact", "Brenda's Equal", "National Treasure (Pending)", "Seventy-Seventh Foot Of The Driller", "The Headset Itself", "Just Joe. That's Enough." };
        public static string Title => Titles[Mathf.Clamp((Level - 1), 0, Titles.Length - 1)];
    }
}
