using System.Runtime.CompilerServices;
using LethalLib.Modules;
using MoreShipUpgrades.Managers;
using MoreShipUpgrades.Misc.Upgrades;
using MoreShipUpgrades.UI.TerminalNodes;
using UnityEngine;

namespace SwimmingLessonsMod
{
    /// <summary>Lategame Upgrades (soft dependency): the lessons become two of its shared one-time upgrades, bought in
    /// its own menu (with its currency settings) and kept, synced and reset by it. Lategame Upgrades has no API for
    /// adding upgrades from another mod, so this does what its own upgrades do: a network prefab with the upgrade
    /// component, the type added to UpgradeBus.upgradeTypes (it then calls RegisterTerminalNode and
    /// RegisterScrapToUpgrade on it), and "is it bought" read from BaseUpgrade.GetActiveUpgrade. Only touched when
    /// Lategame Upgrades is installed: nothing else in this mod refers to its types.</summary>
    internal static class LguBridge
    {
        internal static GameObject SwimPrefab, SandPrefab;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Register()
        {
            SwimPrefab = MakePrefab<SwimLessonUpgrade>("SwimmingLessonsLguUpgrade");
            SandPrefab = MakePrefab<SandLessonUpgrade>("SandLessonsLguUpgrade");
            UpgradeBus.Instance.upgradeTypes.Add(typeof(SwimLessonUpgrade));
            UpgradeBus.Instance.upgradeTypes.Add(typeof(SandLessonUpgrade));
            Plugin.Log.LogInfo("Lategame Upgrades found: the lessons are sold in its menu");
        }

        static GameObject MakePrefab<T>(string name) where T : Component
        {
            var go = NetworkPrefabs.CreateNetworkPrefab(name);   // LethalLib: a NetworkObject with a stable hash, registered
            go.AddComponent<T>();
            go.hideFlags = HideFlags.HideAndDontSave;
            return go;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Active(string name) => UpgradeBus.Instance != null && BaseUpgrade.GetActiveUpgrade(name);

        /// <summary>The host's price on the menu entry; a free lesson isn't listed (and counts as bought anyway).</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Apply()
        {
            if (UpgradeBus.Instance == null) return;
            foreach (var node in UpgradeBus.GetUpgradeNodes())
            {
                var l = node.OriginalName == Lessons.Swim.Name ? Lessons.Swim : node.OriginalName == Lessons.Sand.Name ? Lessons.Sand : null;
                if (l == null) continue;
                node.UnlockPrice = l.Price;
                node.Visible = l.Sold;
            }
        }

        internal static CustomTerminalNode Node(Lesson l, GameObject prefab) =>
            UpgradeBus.Instance.SetupOneTimeTerminalNode(l.Name, shareStatus: true, enabled: true, price: l.Price, overrideName: "",
                prefab: prefab, alternateCurrency: false, purchaseMode: PurchaseMode.CompanyCredits);
    }

    /// <summary>Swimming Lessons as a Lategame Upgrades one-time upgrade. Its effect is read by the swimming code.</summary>
    public class SwimLessonUpgrade : OneTimeUpgrade
    {
        public override bool CanInitializeOnStart => !Lessons.Swim.Need;
        void Awake() { upgradeName = Lessons.Swim.Name; overridenUpgradeName = Lessons.Swim.Name; }
        public override string GetDisplayInfo(int price = -1) => $"${price} - {Lessons.Swim.Short}";
        public new static void RegisterUpgrade() { }
        public new static CustomTerminalNode RegisterTerminalNode() => LguBridge.Node(Lessons.Swim, LguBridge.SwimPrefab);
        public new static (string, string[]) RegisterScrapToUpgrade() => (Lessons.Swim.Name, new string[0]);
    }

    /// <summary>Sand Lessons as a Lategame Upgrades one-time upgrade.</summary>
    public class SandLessonUpgrade : OneTimeUpgrade
    {
        public override bool CanInitializeOnStart => !Lessons.Sand.Need;
        void Awake() { upgradeName = Lessons.Sand.Name; overridenUpgradeName = Lessons.Sand.Name; }
        public override string GetDisplayInfo(int price = -1) => $"${price} - {Lessons.Sand.Short}";
        public new static void RegisterUpgrade() { }
        public new static CustomTerminalNode RegisterTerminalNode() => LguBridge.Node(Lessons.Sand, LguBridge.SandPrefab);
        public new static (string, string[]) RegisterScrapToUpgrade() => (Lessons.Sand.Name, new string[0]);
    }
}
