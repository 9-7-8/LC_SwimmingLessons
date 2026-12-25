using System;
using System.Linq;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace SwimmingLessonsMod
{
    /// <summary>Store Sections (soft dependency, 0.2.0 or later): the lessons' store lines (written by Lessons.StoreList straight
    /// after the item list) go in a SWIMMING LESSONS section of their own. Store Sections doesn't group the game's SHIP
    /// UPGRADES list, which is why the lessons aren't listed there. Without Store Sections the lines end the item list.</summary>
    internal static class StoreSectionsSupport
    {
        internal const string Guid = "nine78.storesections", Section = "SWIMMING LESSONS";
        /// <summary>Where the section sits in the store: after FUN (500), before Pegasus (610) and Silver Bars (620).</summary>
        const int SectionOrder = 605;

        internal static void Register()
        {
            if (!Chainloader.PluginInfos.ContainsKey(Guid)) return;
            try
            {
                var api = TypeFinder.Find("StoreSectionsMod.Api");
                var add = AccessTools.Method(api, "AddSection", new[] { typeof(string), typeof(string), typeof(int) });
                var set = AccessTools.Method(api, "SetSection", new[] { typeof(string), typeof(string) });
                if (add == null || set == null) { Plugin.Log.LogInfo("Store Sections is older than 0.2.0: the lessons stay at the end of the item list"); return; }
                add.Invoke(null, new object[] { Section, Section, SectionOrder });
                foreach (var name in Lessons.All.Select(l => l.Name)) set.Invoke(null, new object[] { name, Section });
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't give the lessons their Store Sections section: " + e.Message); }
        }
    }
}
