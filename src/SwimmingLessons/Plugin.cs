using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SwimmingLessonsMod
{
    /// <summary>Swimming Lessons: swim in water and climb out of ditches. By default the crew first researches "Swimming Lessons"
    /// with Company R&amp;D, or without it buys them in the store (saved with the ship, synced, lost when fired); a setting
    /// makes swimming free.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("evaisa.lethallib")]
    [BepInDependency(LethalConfigSupport.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LobbyCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(StoreSectionsSupport.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Lessons.CrdGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.swimminglessons", Name = "Swimming Lessons", Version = "0.3.2";
        internal const string Description = "Swim in water and climb out of ditches; float up out of quicksand. Research Swimming Lessons and Sand Lessons with Company R&D, or buy them in the store without it (or make them free in the settings).";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<Unlock> SwimMode, SandMode;
        internal static ConfigEntry<int> SwimPrice, SandPrice, SwimSpeed;
        internal static ConfigEntry<float> RiseSpeed, SinkSpeed, ClimbHeight;

        internal static bool On => Enabled == null || Enabled.Value;

        /// <summary>Settings files from 0.1.0 have an on/off NeedX setting: off (free) becomes Free, anything else the
        /// default. The old line is then dropped from the file.</summary>
        Unlock Old(string key)
        {
            try
            {
                var orphans = Traverse.Create(Config).Property("OrphanedEntries").GetValue<System.Collections.Generic.Dictionary<ConfigDefinition, string>>();
                var d = orphans?.Keys.FirstOrDefault(k => k.Section == "Lessons" && k.Key == key);
                if (d == null) return Unlock.CompanyRnD;
                bool need = !string.Equals(orphans[d]?.Trim(), "false", System.StringComparison.OrdinalIgnoreCase);
                orphans.Remove(d);
                Log.LogInfo($"Settings from 0.1.0: {key} = {(need ? "true" : "false")} becomes {(need ? Unlock.CompanyRnD : Unlock.Free)}.");
                return need ? Unlock.CompanyRnD : Unlock.Free;
            }
            catch { return Unlock.CompanyRnD; }   // BepInEx's list of old lines couldn't be read: the same as no old line
        }

        /// <summary>A settings file from 0.2.x that still has that version's default (Store, written as
        /// "# Default value: Store") moves to today's default, CompanyRnD, once. Store set by hand
        /// looks the same and moves too (set it again to keep it). Without Company R&amp;D CompanyRnD sells them anyway.</summary>
        static bool OldDefault(string[] file, string key)
        {
            if (file == null) return false;
            for (int i = 0; i < file.Length; i++)
            {
                var line = file[i].Trim();
                if (!line.StartsWith(key + " ") && !line.StartsWith(key + "=")) continue;
                if (line.Substring(line.IndexOf('=') + 1).Trim() != "Store") return false;
                for (int j = i - 1; j >= 0 && file[j].Trim().StartsWith("#"); j--)
                    if (file[j].Trim() == "# Default value: Store") return true;
                return false;
            }
            return false;
        }

        void Moved(ConfigEntry<Unlock> e, bool old)
        {
            if (!old || e.Value != Unlock.Store) return;
            e.Value = Unlock.CompanyRnD;
            Log.LogInfo($"Settings from 0.2.x: {e.Definition.Key} was the old default (Store); it's now the new default, CompanyRnD (bought in the store without Company R&D).");
        }

        void Awake()
        {
            Log = Logger;
            string[] file = null;
            // read before the first Bind, which rewrites the file with today's defaults
            try { if (System.IO.File.Exists(Config.ConfigFilePath)) file = System.IO.File.ReadAllLines(Config.ConfigFilePath); }
            catch { /* an unreadable file is treated as a new one: nothing to move */ }
            bool oldSwim = OldDefault(file, "SwimmingLessonsUnlockedBy"), oldSand = OldDefault(file, "SandLessonsUnlockedBy");
            Config.SaveOnConfigSet = false;   // the settings file is written once below, not once per Bind
            Enabled = Config.Bind("General", "Enabled", true,
                "Swimming in water (hold Jump to rise to the surface and stay there, swim faster than the game's slow wading, hold Jump against a bank to climb out) and in quicksand (hold Jump to float up instead of sinking, and climb out of sand pits).");
            SwimMode = Config.Bind("Lessons", "SwimmingLessonsUnlockedBy", Old("NeedSwimmingLessons"),
                "How the crew gets Swimming Lessons. CompanyRnD (default): researched with Company R&D, paid in scrap, a project of their own (without Company R&D they're sold in the store instead, and the log says so once). Store: nobody can swim in water until the crew buys them in the store (their own line, in a SWIMMING LESSONS section with Store Sections; kept in the save and lost when you're fired). Free: everyone can swim from the start, and they aren't sold. The host's setting counts for everyone.");
            SwimPrice = Config.Bind("Lessons", "SwimmingLessonsPrice", 150, new ConfigDescription(
                "What Swimming Lessons cost when they're sold in the store. The host's price counts for everyone.",
                new AcceptableValueRange<int>(0, 2000)));
            SandMode = Config.Bind("Lessons", "SandLessonsUnlockedBy", Old("NeedSandLessons"),
                "Sand Lessons: swimming in quicksand. CompanyRnD (default): researched with Company R&D (without it: sold in the store, and the log says so once). Store: nobody can float up out of quicksand until the crew buys Sand Lessons (sold like Swimming Lessons). Free: everyone can from the start, and they aren't sold. The host's setting counts for everyone.");
            SandPrice = Config.Bind("Lessons", "SandLessonsPrice", 100, new ConfigDescription(
                "What Sand Lessons cost when they're sold in the store. The host's price counts for everyone.",
                new AcceptableValueRange<int>(0, 2000)));
            Moved(SwimMode, oldSwim); Moved(SandMode, oldSand);
            SwimSpeed = Config.Bind("Swimming", "SwimSpeedPercent", 60, new ConfigDescription(
                "How fast you swim, in percent of your walking speed (heavy loot slows you as on land). The game's own speed in water is about 31%.",
                new AcceptableValueRange<int>(31, 100)));
            RiseSpeed = Config.Bind("Swimming", "RiseSpeed", 2.5f, new ConfigDescription(
                "How fast you rise while holding Jump, in metres per second.",
                new AcceptableValueRange<float>(0.5f, 6f)));
            SinkSpeed = Config.Bind("Swimming", "SinkSpeed", 0.8f, new ConfigDescription(
                "How fast you sink when you let go of Jump, in metres per second. The game drowns you after about 12 seconds with your head under water.",
                new AcceptableValueRange<float>(0.1f, 4f)));
            ClimbHeight = Config.Bind("Swimming", "ClimbOutHeight", 1.6f, new ConfigDescription(
                "How high above the water (or quicksand) you can climb out onto a bank or ledge, in metres, by holding Jump and moving into it.",
                new AcceptableValueRange<float>(0.5f, 3f)));
            Config.Save();
            Config.SaveOnConfigSet = true;

            LethalConfigSupport.TryRegister(Config, Description, Logger,
                "General/Enabled", "Swimming/SwimSpeedPercent", "Swimming/RiseSpeed", "Swimming/SinkSpeed", "Swimming/ClimbOutHeight");
            LobbyCompat.TryRegister(Logger);
            Lessons.Register();
            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Lessons));
            harmony.PatchAll(typeof(Swimmer));
            harmony.PatchAll(typeof(SandFloat));
#if DEBUG
            var go = new GameObject("SwimmingLessonsTest") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            SelfTest.Start(go);
#endif
            Log.LogInfo($"{Name} {Version} loaded (Swimming Lessons {Lessons.Swim.Mode}{(Lessons.Swim.Need ? " $" + SwimPrice.Value : "")}, Sand Lessons {Lessons.Sand.Mode}{(Lessons.Sand.Need ? " $" + SandPrice.Value : "")}; Company R&D {(Lessons.HasCrd ? "installed" : "not installed")}){(On ? "" : "; it's turned off in the settings")}");
        }
    }
}
