using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using GameNetcodeStuff;
using HarmonyLib;
using LethalLib.Modules;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SwimmingLessonsMod
{
    /// <summary>One lesson: Swimming Lessons (water) or Sand Lessons (quicksand). With Company R&amp;D it's a research project
    /// of its own (the default). Otherwise it's
    /// bought: a game ship upgrade underneath (LethalLib, spawns nothing: unlockableType 1, spawnPrefab off, no prefab), so the
    /// game's own code buys it, tells every player, saves it and clears it when the crew is fired; but it's listed as a line of
    /// its own in the store's item list (in a SWIMMING LESSONS section with Store Sections), never in SHIP UPGRADES.
    /// The host's mode and price settings are sent to every client.</summary>
    internal class Lesson
    {
        internal string Name, Word, Short, About, Bought;
        internal ConfigEntry<Unlock> ModeEntry;
        internal string ResearchId;
        internal ConfigEntry<int> PriceEntry;
        internal UnlockableItem Item;
        internal TerminalNode BuyNode1, BuyNode2, InfoNode, FreeNode;

        internal Unlock? HostMode;
        internal int? HostPrice;
        internal bool? LastOwned;

        /// <summary>The host's way to get it (Store, Free or Company R&amp;D research; CompanyRnD by default).
        /// CompanyRnD without Company R&amp;D works as Store and says so once in the log.</summary>
        internal Unlock Mode
        {
            get
            {
                var m = Lessons.IsHost ? ModeEntry.Value : HostMode ?? ModeEntry.Value;
                if (m == Unlock.CompanyRnD && !Lessons.HasCrd)
                {
                    if (!Lessons.warnedNoCrd) { Lessons.warnedNoCrd = true; Plugin.Log.LogWarning("Company R&D isn't installed: the lessons set to CompanyRnD (the default) are sold in the store instead, as their own lines (the SWIMMING LESSONS section with Store Sections). Set them to Store or Free to stop this warning."); }
                    return Unlock.Store;
                }
                return m;
            }
        }

        /// <summary>The crew must buy it.</summary>
        internal bool Need => Mode == Unlock.Store;
        internal int Price => Lessons.IsHost ? PriceEntry.Value : HostPrice ?? PriceEntry.Value;

        int id = -1;

        /// <summary>Where the hidden ship upgrade sits in the game's unlockables list (the first entry with its name), or -1.
        /// Asked several times a frame (Watch, CanUse), so the place found last time is checked first and the list is only
        /// searched when that entry is no longer it.</summary>
        internal int Id
        {
            get
            {
                if (StartOfRound.Instance == null || Item == null) return -1;
                var list = StartOfRound.Instance.unlockablesList.unlockables;
                if (id < 0 || id >= list.Count || list[id] == null || list[id].unlockableName != Name)
                {
                    id = -1;
                    for (int i = 0; i < list.Count; i++)
                        if (list[i] != null && list[i].unlockableName == Name) { id = i; break; }
                }
                return id;
            }
        }

        /// <summary>Bought: the game's (hidden) ship upgrade is unlocked.</summary>
        internal bool Owned
        {
            get
            {
                int id = Id;
                return id >= 0 && StartOfRound.Instance.unlockablesList.unlockables[id].hasBeenUnlockedByPlayer;
            }
        }

        /// <summary>The store's line for it, as Store Sections finds it ("* name  //  Price: $n").</summary>
        internal string StoreLine => $"\n* {Name}  //  Price: ${Price}";

        /// <summary>Sold in the store: Swimming Lessons controls swimming and this lesson is bought (not free, not researched).</summary>
        internal bool Sold => Lessons.Control == Api.Control.SwimmingLessons && Need;

        internal bool CanUse
        {
            get
            {
                if (!Plugin.On) return false;
                switch (Lessons.Control)
                {
                    case Api.Control.Free: return true;
                    case Api.Control.OtherMod:
                        // asked every frame, so a failing other mod isn't logged; the player then swims rather than drowns
                        try { return Api.OtherModUnlocks == null || Api.OtherModUnlocks(Name); }
                        catch { return true; }
                    default:
                        switch (Mode)
                        {
                            case Unlock.Free: return true;
                            case Unlock.CompanyRnD:
                                // asked every frame, so a failing Company R&D isn't logged; not researched until it answers
                                try { return Lessons.Researched(ResearchId); } catch { return false; }
                            default: return Owned;
                        }
                }
            }
        }

        /// <summary>What buying it says when it isn't sold.</summary>
        internal string NotSoldText => Lessons.Control == Api.Control.OtherMod
            ? $"{Name} aren't sold on this ship: {Api.OtherModName} decides who can use them.\n\n"
            : Mode == Unlock.CompanyRnD ? $"{Name} aren't sold on this ship: research them with Company R&D.\n\n"
            : $"No need: everyone on this ship already has {Name}.\n\n";
    }

    internal enum Unlock { Store, Free, CompanyRnD }

    [HarmonyPatch]
    internal static class Lessons
    {
        internal const string CrdGuid = "nine78.companyrnd";
        internal static bool HasCrd => Researched != null;
        internal static System.Func<string, bool> Researched;
        internal static bool warnedNoCrd;
        /// <summary>Company R&amp;D's tag for both projects: things that float (the Float Vest's tag).</summary>
        const string ResearchTag = "floaty";
        /// <summary>The longest answer the terminal lets the player type on each page (maxCharactersToType).</summary>
        const int BuyPageChars = 35, BoughtPageChars = 15, InfoPageChars = 25;
        const string AskMsg = Plugin.Guid + ".ask", SettingsMsg = Plugin.Guid + ".settings";

        internal static Lesson Swim, Sand;
        /// <summary>Both lessons, filled by Register. One array for good: Watch walks it every frame.</summary>
        internal static Lesson[] All = new Lesson[0];
        internal static bool IsHost => NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer;
        static bool heardHost;
        internal static bool HeardHost => IsHost || heardHost;
        static Api.Control? hostControl;
        /// <summary>Who controls swimming: the host's choice (see <see cref="Api"/>).</summary>
        internal static Api.Control Control => IsHost ? Api.ControlledBy : hostControl ?? Api.ControlledBy;

        internal static void Register()
        {
            Swim = new Lesson
            {
                Name = "Swimming Lessons",
                Word = "swimming",
                ModeEntry = Plugin.SwimMode,
                ResearchId = "swimminglessons.swim",
                PriceEntry = Plugin.SwimPrice,
                Short = "Swim: hold Jump in water to rise and float, swim faster, and climb out onto banks.",
                About = "The whole crew learns to swim. In water, hold Jump to rise to the surface and stay there, swim faster than wading, and hold Jump while moving into a bank or ledge to climb out.",
                Bought = "The crew can swim now. In water, hold Jump to rise; hold Jump and move into a bank to climb out.",
            };
            Sand = new Lesson
            {
                Name = "Sand Lessons",
                Word = "sand",
                ModeEntry = Plugin.SandMode,
                ResearchId = "swimminglessons.sand",
                PriceEntry = Plugin.SandPrice,
                Short = "Swim in sand: hold Jump in quicksand to float up instead of sinking, and climb out of sand pits.",
                About = "Swimming lessons, but for quicksand. Hold Jump in quicksand to float up instead of sinking and walk out at full speed; hold Jump while moving into the edge of a sand pit to climb out.",
                Bought = "The crew can swim in sand now. In quicksand, hold Jump to float up; hold Jump and move into the edge to climb out.",
            };
            All = new[] { Swim, Sand };
            if (Chainloader.PluginInfos.ContainsKey(CrdGuid))
            {
                // each lesson is a Company R&D project of its own
                try
                {
                    var api = TypeFinder.Find("CompanyRnD.Api");
                    var add = AccessTools.Method(api, "AddUnlock");
                    foreach (var l in All)
                        add.Invoke(null, new object[] { l.ResearchId, l.Name, l.Short, new[] { ResearchTag }, null });
                    Researched = AccessTools.MethodDelegate<System.Func<string, bool>>(AccessTools.Method(api, "IsResearched"));
                }
                catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't add the lessons to Company R&D's research (CompanyRnD works as Store): " + e.Message); Researched = null; warnedNoCrd = true; }
            }
            foreach (var l in All)
            {
                l.Item = new UnlockableItem
                {
                    unlockableName = l.Name,
                    unlockableType = 1,
                    spawnPrefab = false,
                    prefabObject = null,
                    IsPlaceable = false,
                    alwaysInStock = true,
                    canBeStored = false,
                    maxNumber = 1,
                };
                l.BuyNode1 = Node(l.Word + "BuyNode1", $"You have requested to sign the crew up for {l.Name}.\nTotal cost: [totalCost].\n\nPlease CONFIRM or DENY.\n\n", BuyPageChars);
                l.BuyNode2 = Node(l.Word + "BuyNode2", $"The crew has finished {l.Name}! Your new balance is [playerCredits].\n\n{l.Bought}\n\n", BoughtPageChars);
                l.InfoNode = Node(l.Word + "InfoNode", $"{l.Name.ToUpperInvariant()}\n\n{l.About}\n\nKept until the crew is fired.\n\n", InfoPageChars);
                l.FreeNode = Node(l.Word + "FreeNode", $"No need: everyone on this ship already has {l.Name}.\n\n", InfoPageChars);
                Unlockables.RegisterUnlockable(l.Item, StoreType.ShipUpgrade, l.BuyNode1, l.BuyNode2, l.InfoNode, l.PriceEntry.Value);
            }
            StoreSectionsSupport.Register();
            foreach (var l in All) { var _ = l.Mode; }   // the one warning, at load, when Company R&D is missing
            foreach (var l in All)
            {
                l.ModeEntry.SettingChanged += (_, __) => { Apply(); SendToAll(); };
                l.PriceEntry.SettingChanged += (_, __) => { Apply(); SendToAll(); };
            }
        }

        static TerminalNode Node(string name, string text, int chars)
        {
            var n = ScriptableObject.CreateInstance<TerminalNode>();
            n.name = name;
            n.displayText = text;
            n.clearPreviousText = true;
            n.maxCharactersToType = chars;
            return n;
        }

        /// <summary>Puts the prices that count (the host's) on the buy pages. LethalLib's SHIP UPGRADES line stays off
        /// (disabled only hides that line; the buy words stay): the lesson's own line is written by <see cref="StoreList"/>.</summary>
        internal static void Apply()
        {
            foreach (var l in All)
            {
                int price = l.Price;
                if (l.BuyNode1 != null) l.BuyNode1.itemCost = price;
                if (l.BuyNode2 != null) l.BuyNode2.itemCost = price;
                var reg = Unlockables.registeredUnlockables.FirstOrDefault(r => r.unlockable == l.Item);
                if (reg != null) { reg.price = price; reg.disabled = true; }
            }
        }

        /// <summary>After LethalLib's keywords: an exact terminal word for each lesson ("buy swimming", "buy sand",
        /// "info swimming"). LethalLib's own word is "swimming-lessons", and the game's parser takes the first word
        /// sharing three letters, so "swimming" alone would give "switch".</summary>
        [HarmonyPostfix, HarmonyPatch(typeof(Terminal), "Start")]
        static void TerminalStart(Terminal __instance)
        {
            var all = __instance.terminalNodes.allKeywords.ToList();
            var buy = all.FirstOrDefault(k => k.word == "buy");
            var info = all.FirstOrDefault(k => k.word == "info");
            foreach (var l in All)
            {
                if (l.BuyNode1 == null || all.Any(k => k.word == l.Word)) continue;
                var kw = ScriptableObject.CreateInstance<TerminalKeyword>();
                kw.name = l.Word; kw.word = l.Word; kw.isVerb = false; kw.defaultVerb = buy;
                all.Add(kw);
                if (buy != null) buy.compatibleNouns = buy.compatibleNouns.Append(new CompatibleNoun(kw, l.BuyNode1)).ToArray();
                if (info != null) info.compatibleNouns = info.compatibleNouns.Append(new CompatibleNoun(kw, l.InfoNode)).ToArray();
            }
            __instance.terminalNodes.allKeywords = all.ToArray();
            Apply();
        }

        /// <summary>The lessons for sale (not yet bought) as lines of their own straight after the store's item list, where
        /// Store Sections puts them in the SWIMMING LESSONS section (without it they end the item list).</summary>
        [HarmonyPrefix, HarmonyPatch(typeof(Terminal), "TextPostProcess")]
        static void StoreList(ref string modifiedDisplayText)
        {
            const string items = "[buyableItemsList]";
            if (modifiedDisplayText == null || !modifiedDisplayText.Contains(items)) return;
            string add = "";
            try { foreach (var l in All) if (l.Item != null && l.Sold && !l.Owned) add += l.StoreLine; }
            catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't list the lessons in the store: " + e.Message); return; }
            if (add.Length > 0) modifiedDisplayText = modifiedDisplayText.Replace(items, items + add);
        }

        /// <summary>When a lesson is free, buying it only says so (nothing is charged).</summary>
        [HarmonyPrefix, HarmonyPatch(typeof(Terminal), "LoadNewNodeIfAffordable")]
        static bool BlockWhenFree(Terminal __instance, TerminalNode node)
        {
            if (node == null || node.shipUnlockableID < 0) return true;
            foreach (var l in All)
                if (l.Item != null && node.shipUnlockableID == l.Id && !l.Sold)
                {
                    l.FreeNode.displayText = l.NotSoldText;
                    __instance.LoadNewNode(l.FreeNode);
                    return false;
                }
            return true;
        }

        // ---------------- the host's settings to every client ----------------
        /// <summary>A lobby has started: forget the last host's settings, and listen for (host: answer requests for) this one's.</summary>
        [HarmonyPostfix, HarmonyPatch(typeof(StartOfRound), "Start")]
        static void Hook()
        {
            heardHost = false; hostControl = null;
            foreach (var l in All) { l.HostMode = null; l.HostPrice = null; l.LastOwned = null; }
            var nm = NetworkManager.Singleton;
            var msg = nm?.CustomMessagingManager;
            if (msg == null) return;
            if (nm.IsServer) msg.RegisterNamedMessageHandler(AskMsg, (client, _) => SendTo(client));
            else
            {
                msg.RegisterNamedMessageHandler(SettingsMsg, (_, reader) =>
                {
                    reader.ReadValueSafe(out int control);
                    hostControl = (Api.Control)control;
                    foreach (var l in All)
                    {
                        reader.ReadValueSafe(out int mode);
                        reader.ReadValueSafe(out int price);
                        l.HostMode = (Unlock)mode; l.HostPrice = price;
                    }
                    heardHost = true;
                    Plugin.Log.LogInfo($"Host's settings: controlled by {hostControl}; " + string.Join(", ", All.Select(l => l.Need ? $"{l.Name} ${l.Price}" : $"{l.Name} {l.Mode}")));
                    Apply();
                });
                using (var w = new FastBufferWriter(4, Allocator.Temp))
                    msg.SendNamedMessage(AskMsg, NetworkManager.ServerClientId, w);
            }
            Apply();
        }

        /// <summary>The lobby is closing: stop listening, so the next lobby's handlers are the only ones.</summary>
        [HarmonyPrefix, HarmonyPatch(typeof(StartOfRound), "OnDestroy")]
        static void Unhook()
        {
            var msg = NetworkManager.Singleton?.CustomMessagingManager;
            if (msg == null) return;
            msg.UnregisterNamedMessageHandler(AskMsg);
            msg.UnregisterNamedMessageHandler(SettingsMsg);
        }

        static void SendTo(ulong client)
        {
            var msg = NetworkManager.Singleton?.CustomMessagingManager;
            if (msg == null || client == NetworkManager.ServerClientId) return;
            using (var w = new FastBufferWriter(32, Allocator.Temp))
            {
                w.WriteValueSafe((int)Api.ControlledBy);
                foreach (var l in All)
                {
                    w.WriteValueSafe((int)l.ModeEntry.Value);
                    w.WriteValueSafe(l.PriceEntry.Value);
                }
                msg.SendNamedMessage(SettingsMsg, client, w);
            }
        }

        static void SendToAll()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || !nm.IsListening) return;
            foreach (var c in nm.ConnectedClientsIds) SendTo(c);
        }

        /// <summary>Called every frame for the local player: the moment a lesson is bought, everyone gets the game's
        /// tip. The first look at a lobby (a loaded save) only notes the state.</summary>
        internal static void Watch()
        {
            if (StartOfRound.Instance == null || !HeardHost) return;
            foreach (var l in All)
            {
                bool now = l.Sold && l.Owned;
                if (l.LastOwned == false && now && HUDManager.Instance != null && Plugin.On)
                {
                    HUDManager.Instance.DisplayTip(l.Name, l.Bought);
                    Plugin.Log.LogInfo($"{l.Name} bought");
                }
                l.LastOwned = now;
            }
        }
    }
}
