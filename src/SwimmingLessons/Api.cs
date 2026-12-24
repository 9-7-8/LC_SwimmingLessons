using System;

namespace SwimmingLessonsMod
{
    /// <summary>For another mod (Modpack Harmonizer's Swimming part) to decide who controls swimming when another mod in the
    /// pack also deals with it. Set from that mod's Awake. The host's <see cref="ControlledBy"/> counts for everyone (it's
    /// sent with the lesson settings); <see cref="OtherModUnlocks"/> runs on each player's own game.</summary>
    public static class Api
    {
        public enum Control
        {
            /// <summary>Swimming Lessons' own rules: researched with Company R&amp;D, bought in the store, or free, by its settings.</summary>
            SwimmingLessons = 0,
            /// <summary>Everyone can swim and swim in sand from the start; nothing is sold.</summary>
            Free = 1,
            /// <summary>Another mod decides (<see cref="OtherModUnlocks"/>); nothing is sold.</summary>
            OtherMod = 2,
        }

        /// <summary>Who controls swimming. Default: Swimming Lessons.</summary>
        public static Control ControlledBy = Control.SwimmingLessons;

        /// <summary>With <see cref="Control.OtherMod"/>: given a lesson's name ("Swimming Lessons" or "Sand Lessons"), whether
        /// the local player can use it.</summary>
        public static Func<string, bool> OtherModUnlocks;

        /// <summary>With <see cref="Control.OtherMod"/>: the other mod's name, for the store's "not sold here" page.</summary>
        public static string OtherModName = "another mod";
    }
}
