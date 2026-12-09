using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SwimmingLessonsMod
{
    /// <summary>Swimming Lessons: swim in water and climb out of ditches. By default the crew first buys "Swimming Lessons"
    /// in the store (a ship upgrade: synced, saved, lost when fired, like the others); a setting makes swimming free.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("evaisa.lethallib")]
    [BepInDependency(LethalConfigSupport.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LobbyCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Lessons.LguGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.swimminglessons", Name = "Swimming Lessons", Version = "0.1.0";
        internal const string Description = "Swim in water and climb out of ditches; float up out of quicksand. Buy Swimming Lessons and Sand Lessons first (or make them free in the settings).";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled, NeedSwim, NeedSand;
        internal static ConfigEntry<int> SwimPrice, SandPrice, SwimSpeed;
        internal static ConfigEntry<float> RiseSpeed, SinkSpeed, ClimbHeight;

        internal static bool On => Enabled == null || Enabled.Value;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Swimming in water (hold Jump to rise to the surface and stay there, swim faster than the game's slow wading, hold Jump against a bank to climb out) and in quicksand (hold Jump to float up instead of sinking, and climb out of sand pits).");
            NeedSwim = Config.Bind("Lessons", "NeedSwimmingLessons", true,
                "On: nobody can swim in water until the crew buys Swimming Lessons (in the store, or in Lategame Upgrades' menu if it's installed; kept in the save and lost when you're fired, like the other upgrades). Off: everyone can swim from the start, and it isn't sold. The host's setting counts for everyone.");
            SwimPrice = Config.Bind("Lessons", "SwimmingLessonsPrice", 150, new ConfigDescription(
                "What Swimming Lessons cost. The host's price counts for everyone.",
                new AcceptableValueRange<int>(0, 2000)));
            NeedSand = Config.Bind("Lessons", "NeedSandLessons", true,
                "Sand Lessons: swimming in quicksand. On: nobody can float up out of quicksand until the crew buys Sand Lessons (sold like Swimming Lessons). Off: everyone can from the start, and it isn't sold. The host's setting counts for everyone.");
            SandPrice = Config.Bind("Lessons", "SandLessonsPrice", 100, new ConfigDescription(
                "What Sand Lessons cost. The host's price counts for everyone.",
                new AcceptableValueRange<int>(0, 2000)));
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

            LethalConfigSupport.TryRegister(Config, Description, Logger,
                "General/Enabled", "Swimming/SwimSpeedPercent", "Swimming/RiseSpeed", "Swimming/SinkSpeed", "Swimming/ClimbOutHeight");
            LobbyCompat.TryRegister(Logger);
            Lessons.Register();
            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Lessons));   // by type: the Lategame Upgrades classes must never be loaded without it
            harmony.PatchAll(typeof(Swimmer));
            harmony.PatchAll(typeof(SandFloat));
#if DEBUG
            var go = new GameObject("SwimmingLessonsTest") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            SelfTest.Start(go);
#endif
            Log.LogInfo($"{Name} {Version} loaded (Swimming Lessons {(NeedSwim.Value ? "$" + SwimPrice.Value : "free")}, Sand Lessons {(NeedSand.Value ? "$" + SandPrice.Value : "free")}, sold in {(Lessons.UseLgu ? "Lategame Upgrades' menu" : "the store")}){(On ? "" : "; it's turned off in the settings")}");
        }
    }
}
