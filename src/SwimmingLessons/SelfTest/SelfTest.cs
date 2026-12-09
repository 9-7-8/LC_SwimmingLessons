using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using GameNetcodeStuff;
using UnityEngine;

namespace SwimmingLessonsMod
{
    /// <summary>Debug builds only (never in a release). With --swimlessons-test, during Modpack Builder's smoke test on a
    /// moon with open water (March), holding Jump and the move keys by code:
    /// Swimming Lessons: the store or Lategame Upgrades entry, the terminal word, locked before buying, buying, rising to
    /// the surface, floating without the game's drowning, sinking when Jump is let go, climbing out onto a ledge, out of
    /// shallow ditch water, and a fall into deep water.
    /// Sand Lessons (on a small quicksand patch the test makes from a copy of the moon's water trigger): sinking while
    /// locked, buying, floating up when Jump is held, climbing out of the pit onto a ledge.
    /// Pictures: BepInEx/swimlessons-N-*.png. Lines start "SL FACT" / "SL PASS" / "SL FAIL".
    /// --sl-free: both lessons free (not listed, buying refused). LAN: the joining player (--mb-lan-join) checks it hears
    /// the host (with --sl-client-free its own settings say free), buys Swimming Lessons as a client and swims; the host
    /// only watches the purchase arrive.</summary>
    internal static class SelfTest
    {
        static string[] Args => Environment.GetCommandLineArgs();
        static bool Has(string a) => Args.Contains(a);

        internal static void Start(GameObject host)
        {
            if (!Has("--swimlessons-test")) return;
            bool joiner = Has("--mb-lan-join");
            bool free = joiner ? Has("--sl-client-free") : Has("--sl-free");
            var mode = free ? Unlock.Free : Has("--sl-crd") ? Unlock.CompanyRnD : Unlock.Store;
            Plugin.SwimMode.Value = mode;
            Plugin.SandMode.Value = mode;
            host.AddComponent<Runner>();
            new HarmonyLib.Harmony(Plugin.Guid + ".test").Patch(HarmonyLib.AccessTools.Method(typeof(StartOfRound), "StartGame"),
                prefix: new HarmonyLib.HarmonyMethod(typeof(SelfTest), nameof(BeforeStartGame)));
            Plugin.Log.LogInfo($"SL FACT test = on, role={(joiner ? "joiner" : "host")}, own modes swim={Plugin.SwimMode.Value} sand={Plugin.SandMode.Value}, prices {Plugin.SwimPrice.Value}/{Plugin.SandPrice.Value}, Lategame Upgrades={Lessons.UseLgu}");
        }

        /// <summary>--sl-weather=Flooded (or any weather): the host's moon gets that weather for the landing.</summary>
        static void BeforeStartGame(StartOfRound __instance)
        {
            string w = Args.FirstOrDefault(a => a.StartsWith("--sl-weather="))?.Substring("--sl-weather=".Length);
            if (w == null || __instance.currentLevel == null || !__instance.IsServer) return;
            if (Enum.TryParse<LevelWeatherType>(w, out var weather)) { __instance.currentLevel.currentWeather = weather; Fact("weather_forced = " + weather); }
        }

        static void Fact(string s) => Plugin.Log.LogInfo("SL FACT " + s);
        static void Check(bool ok, string name, string detail = "") => Plugin.Log.LogInfo($"SL {(ok ? "PASS" : "FAIL")} {name}{(detail != "" ? " (" + detail + ")" : "")}");

        class Spot { public Collider Water; public Vector3 Bottom; public float Surface; public float Depth => Surface - Bottom.y; }

        class Runner : MonoBehaviour
        {
            bool started;
            int pictures;
            Vector3 dry;

            void Update()
            {
                var sor = StartOfRound.Instance;
                var me = sor?.localPlayerController;
                if (started || sor == null || me == null || !sor.shipHasLanded || RoundManager.Instance == null || !RoundManager.Instance.dungeonCompletedGenerating) return;
                started = true;
                StartCoroutine(Has("--mb-lan-join") ? Joiner() : Has("--mb-lan-host") ? LanHost() : Host());
            }

            static string Root(Transform t) { while (t.parent != null) t = t.parent; return t.name; }

            static PlayerControllerB Me => StartOfRound.Instance.localPlayerController;
            static float Feet => Me.transform.position.y;
            static float Eyes => Me.gameplayCamera.transform.position.y;
            static bool Alive => !Me.isPlayerDead;

            /// <summary>Buys a lesson the way the crew would: the game's upgrade RPC with the new credit total, or Lategame
            /// Upgrades' own purchase.</summary>
            static void Buy(Lesson l)
            {
                if (Lessons.UseLgu) { TestLgu.Buy(l.Name); return; }
                var term = FindObjectOfType<Terminal>();
                if (term.groupCredits < l.Price) term.groupCredits = l.Price + 100;   // test only
                StartOfRound.Instance.BuyShipUnlockableServerRpc(l.Id, term.groupCredits - l.Price);
            }

            IEnumerator Host()
            {
                yield return new WaitForSecondsRealtime(6f);
                var sor = StartOfRound.Instance;
                var term = FindObjectOfType<Terminal>();
                dry = Me.transform.position;
                bool need = Lessons.Swim.Sold;
                Fact($"controlled by {Lessons.Control} (other mod: {Api.OtherModName})");
                Fact($"moon = {sor.currentLevel?.PlanetName}, Lategame Upgrades = {Lessons.UseLgu}, ids {Lessons.Swim.Id}/{Lessons.Sand.Id}, need = {need}, prices {Lessons.Swim.Price}/{Lessons.Sand.Price}, credits = {term?.groupCredits}");

                foreach (var q in FindObjectsOfType<QuicksandTrigger>().GroupBy(q => (q.isWater, q.isInsideWater, Root(q.transform))))
                    Fact($"triggers: {q.Count()} x {(q.Key.isWater ? "water" : "quicksand")}{(q.Key.isInsideWater ? " (inside)" : "")} under {q.Key.Item3}, e.g. {q.First().name} bounds {q.First().GetComponent<Collider>()?.bounds.size} top {q.First().GetComponent<Collider>()?.bounds.max.y:0.0}");
                var flood = FindObjectOfType<FloodWeather>();
                if (flood != null) Fact($"flood: {flood.name} active={flood.isActiveAndEnabled} y={flood.transform.position.y:0.0}, water triggers under it: {flood.GetComponentsInChildren<QuicksandTrigger>(true).Count(t => t.isWater)}");

                if (Lessons.UseLgu)
                {
                    Fact("lgu nodes: " + TestLgu.Describe());
                    Check(TestLgu.Listed(Lessons.Swim.Name, Lessons.Swim.Price) == need && TestLgu.Listed(Lessons.Sand.Name, Lessons.Sand.Price) == need,
                        need ? "lgu_menu_lists_both_lessons" : "lgu_menu_hides_free_lessons");
                    Check(Lessons.Swim.Id < 0 && Lessons.Sand.Id < 0, "not_in_game_store_with_lgu");
                }
                else
                {
                    Check(Lessons.Swim.Id >= 0 && Lessons.Sand.Id >= 0, "unlockables_registered", $"ids {Lessons.Swim.Id}, {Lessons.Sand.Id} of {sor.unlockablesList.unlockables.Count}");
                    string store = StoreText(term);
                    Fact("store_lines = " + string.Join(" | ", (store ?? "").Split('\n').Where(x => x.Contains("Lessons")).Select(x => x.Trim())));
                    bool both = store != null && store.Contains($"Swimming Lessons    //    Price: ${Lessons.Swim.Price}") && store.Contains($"Sand Lessons    //    Price: ${Lessons.Sand.Price}");
                    bool none = store != null && !store.Contains("Lessons");
                    Check(need ? both : none, need ? "store_lists_both_lessons" : "store_hides_free_lessons");
                    foreach (var (sentence, l) in new[] { ("buy swimming", Lessons.Swim), ("buy sand", Lessons.Sand), ("buy swimming lessons", Lessons.Swim) })
                    {
                        var typed = Typed(term, sentence);
                        Fact($"typed '{sentence}' -> {typed?.name ?? "null"} (unlockable {typed?.shipUnlockableID}, cost {typed?.itemCost})");
                        Check(typed != null && typed.shipUnlockableID == l.Id && typed.isConfirmationNode, "terminal_" + sentence.Replace(' ', '_'));
                    }
                    var info = Typed(term, "info sand");
                    Check(info != null && info.displayText.Contains("SAND LESSONS"), "terminal_info_sand");
                    if (!need)
                        foreach (var l in Lessons.All)
                        {
                            int before = term.groupCredits;
                            term.LoadNewNodeIfAffordable(l.BuyNode1);
                            Fact($"free: buying {l.Name} shows '{term.currentNode?.displayText?.Trim()}', credits {before} -> {term.groupCredits}");
                            Check(term.currentNode == l.FreeNode && term.groupCredits == before, "buying_refused_when_not_sold_" + l.Word);
                        }
                }
                if (Lessons.Control == Api.Control.OtherMod)
                {
                    // Modpack Harmonizer's CompanyRnD choice: locked until Company R&D's Float Vest is researched
                    Check(!Lessons.Swim.CanUse && !Lessons.Sand.CanUse, "other_mod_locked_without_float_vest");
                    bool set = ResearchFloatVest();
                    Fact($"float vest researched (test): {set}");
                    Check(set && Lessons.Swim.CanUse && Lessons.Sand.CanUse, "other_mod_float_vest_unlocks");
                }
                else if (Lessons.Swim.Mode == Unlock.CompanyRnD)
                {
                    // 5hk: each lesson its own Company R&D project; locked until researched, then usable
                    Check(!Lessons.Swim.CanUse && !Lessons.Sand.CanUse, "crd_locked_before_research");
                    bool set = Research(Lessons.Swim.ResearchId) && Research(Lessons.Sand.ResearchId);
                    Check(set && Lessons.Swim.CanUse && Lessons.Sand.CanUse, "crd_research_unlocks");
                }
                else Check(Lessons.Swim.CanUse == !need && Lessons.Sand.CanUse == !need, need ? "both_locked_at_start" : "both_usable_when_not_sold");
                if (Has("--sl-crd")) Fact($"--sl-crd: Company R&D installed = {Lessons.HasCrd}, modes now {Lessons.Swim.Mode}/{Lessons.Sand.Mode}");

                yield return Water(sor, need);
                yield return SandTests(need);

                Swimmer.TestJumpHeld = false; Swimmer.TestPush = Vector3.zero;
                if (Alive) Me.TeleportPlayer(dry);
                Fact("done");
            }

            IEnumerator Water(StartOfRound sor, bool need)
            {
                var spot = FindSpot(3.5f, 12f, sor.elevatorTransform.position, 250f, 4f);
                if (spot == null) { Check(false, "found_deep_water"); yield break; }
                Fact($"water = {spot.Water.name} ({spot.Water.GetType().Name}, bounds {spot.Water.bounds.size}), spot {spot.Bottom}, surface {spot.Surface:0.00}, depth {spot.Depth:0.00}, {Vector3.Distance(spot.Bottom, sor.elevatorTransform.position):0} m from the ship");

                if (need)
                {
                    Me.TeleportPlayer(spot.Bottom + Vector3.up * 0.1f);
                    Swimmer.TestJumpHeld = true;
                    yield return new WaitForSecondsRealtime(3f);
                    Fact($"locked: swimming={Swimmer.Swimming}, eyes {Eyes - spot.Surface:+0.00;-0.00} vs surface");
                    Check(!Swimmer.Swimming && Eyes < spot.Surface && Alive, "swim_locked_before_lessons");
                    Swimmer.TestJumpHeld = false;
                    Me.TeleportPlayer(dry);
                    yield return new WaitForSecondsRealtime(5f);   // get the air back

                    Buy(Lessons.Swim);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Fact($"bought swimming: Owned={Lessons.Swim.Owned}, CanUse={Lessons.Swim.CanUse}, tip '{HUDManager.Instance.tipsPanelHeader.text}' / '{HUDManager.Instance.tipsPanelBody.text}'");
                    Check(Lessons.Swim.Owned && Lessons.Swim.CanUse && !Lessons.Sand.CanUse, "bought_swimming_only");
                    Check(HUDManager.Instance.tipsPanelHeader.text == Lessons.Swim.Name, "swim_unlock_tip_shown");
                    Shot("swim-unlock-tip");
                    yield return new WaitForSecondsRealtime(1f);
                }

                // rise to the surface and float there without drowning
                Me.TeleportPlayer(spot.Bottom + Vector3.up * 0.1f);
                yield return new WaitForSecondsRealtime(0.5f);
                Swimmer.TestJumpHeld = true;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 10f && Eyes < spot.Surface + 0.1f && Alive) yield return null;
                float rise = Time.realtimeSinceStartup - t0;
                Fact($"rise: {rise:0.0} s from {spot.Depth:0.0} m down; eyes {Eyes - spot.Surface:+0.00;-0.00} vs surface; swimming={Swimmer.Swimming}");
                Check(Eyes > spot.Surface && Alive, "rise_to_surface", $"{rise:0.0} s");
                yield return new WaitForSecondsRealtime(0.5f);
                float air0 = StartOfRound.Instance.drowningTimer;
                yield return new WaitForSecondsRealtime(4f);
                Fact($"afloat 4 s: drowningTimer {air0:0.000} -> {StartOfRound.Instance.drowningTimer:0.000}, underwater filter={HUDManager.Instance.setUnderwaterFilter}, eyes {Eyes - spot.Surface:+0.00;-0.00}, alive={Alive}");
                Check(StartOfRound.Instance.drowningTimer >= air0 - 0.001f && Eyes > spot.Surface && Alive, "afloat_no_drowning");
                Shot("afloat");

                // let go: sink
                Swimmer.TestJumpHeld = false;
                float f0 = Feet;
                yield return new WaitForSecondsRealtime(1.5f);
                Fact($"sink: feet {f0:0.00} -> {Feet:0.00}");
                Check(Feet < f0 - 0.5f && Alive, "sinks_without_jump");

                // swim across: speed while floating
                Swimmer.TestJumpHeld = true;
                yield return new WaitForSecondsRealtime(2f);

                // climb out onto a ledge 0.9 m above the water
                yield return ClimbOnto(spot.Surface, spot.Bottom.y, 0.9f, "climb_out_onto_ledge");

                // shallow ditch water and a bank too high to jump up in the game
                var shallow = FindSpot(0.4f, 0.95f, spot.Bottom, 120f, 1.5f);
                if (shallow == null) Fact("no shallow water found: climb_out_of_shallow_ditch skipped");
                else
                {
                    Fact($"shallow spot {shallow.Bottom}, depth {shallow.Depth:0.00}");
                    Swimmer.TestJumpHeld = false;
                    Me.TeleportPlayer(shallow.Bottom + Vector3.up * 0.1f);
                    yield return new WaitForSecondsRealtime(1f);
                    Swimmer.TestJumpHeld = true;
                    yield return ClimbOnto(shallow.Surface, shallow.Bottom.y, 1.4f, "climb_out_of_shallow_ditch");
                }

                // a 15 m fall into deep water
                Swimmer.TestJumpHeld = false;
                Me.TeleportPlayer(dry);
                yield return new WaitForSecondsRealtime(2f);
                int hp1 = Me.health;
                Me.TeleportPlayer(new Vector3(spot.Bottom.x, spot.Surface + 15f, spot.Bottom.z));
                yield return new WaitForSecondsRealtime(4f);
                Fact($"fall: health {hp1} -> {Me.health}, alive={Alive}, in water={Swimmer.InWater}");
                Check(Alive && Me.health == hp1, "fall_into_deep_water_no_damage");
                Swimmer.TestJumpHeld = true;
                yield return new WaitForSecondsRealtime(3f);
                Swimmer.TestJumpHeld = false;
                if (Alive) Me.TeleportPlayer(dry);
                yield return new WaitForSecondsRealtime(4f);
            }

            IEnumerator SandTests(bool need)
            {
                if (!Alive) { Fact("dead: sand tests skipped"); yield break; }
                // the game's own quicksand (Rainy weather spawns pits; run with --sl-weather=Rainy), nearest to the ship
                // (one on terrain: the game doesn't sink you in a pit that lies on rock)
                var real = FindObjectsOfType<QuicksandTrigger>()
                    .Where(x => !x.isWater && x.isActiveAndEnabled && x.GetComponent<Collider>() != null && OnTerrain(x.GetComponent<Collider>().bounds.center))
                    .OrderBy(x => Vector3.Distance(x.transform.position, dry)).FirstOrDefault();
                GameObject go = null;
                Collider box;
                Vector3 at;
                if (real != null)
                {
                    box = real.GetComponent<Collider>();
                    at = box.bounds.center;
                    if (Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out var floor, 20f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) at = floor.point;
                    Fact($"quicksand: the game's own, {real.name} at {at}, {Vector3.Distance(at, dry):0} m from the ship");
                }
                else
                {
                    // none on this moon: a 4 x 4 m patch of our own on open terrain near the ship (the game only sinks you on terrain)
                    at = dry + Me.transform.forward * 6f;
                    for (float r = 6f; r <= 60f; r += 3f)
                    {
                        bool found = false;
                        for (int a = 0; a < 12 && !found; a++)
                        {
                            Vector3 probe = dry + Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward * r;
                            if (Physics.Raycast(probe + Vector3.up * 30f, Vector3.down, out var g, 60f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)
                                && g.collider.GetComponent("Terrain") != null && !Physics.CheckSphere(g.point + Vector3.up * 0.5f, 3f, 1 << 13, QueryTriggerInteraction.Collide))
                            { at = g.point; found = true; }
                        }
                        if (found) break;
                    }
                    go = new GameObject("SwimmingLessonsTestQuicksand") { layer = 13 };
                    go.transform.position = at;
                    var b = go.AddComponent<BoxCollider>();
                    b.isTrigger = true;
                    b.center = new Vector3(0f, 0.25f, 0f);
                    b.size = new Vector3(4f, 1.5f, 4f);   // top 1 m above the ground
                    var q = go.AddComponent<QuicksandTrigger>();
                    q.isWater = false; q.movementHinderance = 1.6f; q.sinkingSpeedMultiplier = 0.15f;
                    Physics.SyncTransforms();
                    box = b;
                    Fact($"quicksand: none on this moon, made our own at {at}");
                }
                float sandTop = box.bounds.max.y;
                yield return new WaitForSecondsRealtime(0.5f);

                if (need)
                {
                    Me.TeleportPlayer(at + Vector3.up * 0.05f);
                    Swimmer.TestJumpHeld = true;
                    yield return StandOn(4f);
                    Fact($"sand locked: sinkingValue {Me.sinkingValue:0.00}, isSinking={Me.isSinking}, in sand={Swimmer.InSand}, floating={Swimmer.FloatingInSand}, terrain={Me.standingOnTerrain}, surface={Me.currentFootstepSurfaceIndex}, grounded={Me.thisController.isGrounded}, ship room={Me.isInHangarShipRoom}");
                    Check(Me.sinkingValue > 0.4f && Me.isSinking && !Swimmer.FloatingInSand && Alive, "sand_locked_sinks");
                    Swimmer.TestJumpHeld = false;
                    Me.TeleportPlayer(dry);
                    yield return new WaitForSecondsRealtime(3f);
                    Buy(Lessons.Sand);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Fact($"bought sand: Owned={Lessons.Sand.Owned}, CanUse={Lessons.Sand.CanUse}, tip '{HUDManager.Instance.tipsPanelHeader.text}'");
                    Check(Lessons.Sand.Owned && Lessons.Sand.CanUse, "bought_sand_lessons");
                    Check(HUDManager.Instance.tipsPanelHeader.text == Lessons.Sand.Name, "sand_unlock_tip_shown");
                    yield return new WaitForSecondsRealtime(1f);
                }

                // stand and sink, then hold Jump and float back up
                Me.TeleportPlayer(at + Vector3.up * 0.05f);
                Swimmer.TestJumpHeld = false;
                yield return StandOn(3.5f);
                float sunk = Me.sinkingValue;
                Swimmer.TestJumpHeld = true;
                yield return StandOn(2.5f);
                Fact($"sand float: sinkingValue {sunk:0.00} -> {Me.sinkingValue:0.00}, isSinking={Me.isSinking}, floating={Swimmer.FloatingInSand}, alive={Alive}");
                Check(sunk > 0.3f && Me.sinkingValue < 0.1f && !Me.isSinking && Alive, "sand_float_up");
                Shot("sand-float");

                // climb out of a sand pit: a ledge 1 m above the sand
                yield return ClimbOnto(sandTop, at.y, 1f, "climb_out_of_sand_pit");
                if (go != null) Destroy(go);
            }

            /// <summary>Company R&D's Float Vest marked researched in its save (by reflection; test only).</summary>
            static bool ResearchFloatVest() => Research("floatvest");

            static bool Research(string id)
            {
                try
                {
                    var store = HarmonyLib.AccessTools.TypeByName("CompanyRnD.Store");
                    var s = HarmonyLib.AccessTools.Field(store, "S").GetValue(null);
                    var gear = (System.Collections.IDictionary)HarmonyLib.AccessTools.Field(s.GetType(), "Gear").GetValue(s);
                    var prog = gear.Contains(id) ? gear[id] : Activator.CreateInstance(HarmonyLib.AccessTools.TypeByName("CompanyRnD.GearProgress"), true);
                    HarmonyLib.AccessTools.Field(prog.GetType(), "Unlocked").SetValue(prog, true);
                    gear[id] = prog;
                    return true;
                }
                catch (Exception e) { Plugin.Log.LogWarning("research " + id + ": " + e); return false; }
            }

            static bool OnTerrain(Vector3 at) =>
                Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out var g, 20f, StartOfRound.Instance.walkableSurfacesMask, QueryTriggerInteraction.Ignore)
                && g.collider.GetComponent("Terrain") != null && g.normal.y > 0.95f;

            /// <summary>Waits while standing still. The game reads what the player stands on (terrain or not: only terrain
            /// sinks) at each footstep, and a teleported player takes none, so this does what a footstep does.</summary>
            IEnumerator StandOn(float seconds)
            {
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < seconds)
                {
                    Me.GetCurrentMaterialStandingOn();
                    yield return new WaitForSecondsRealtime(0.3f);
                }
            }

            /// <summary>Puts a solid block next to the player, its top `above` metres over the surface, and pushes the
            /// player into it with Jump held: passes when the player stands on top, alive and out of the water/sand.</summary>
            IEnumerator ClimbOnto(float surface, float bottomY, float above, string name)
            {
                Vector3 dir = Me.transform.forward; dir.y = 0; dir.Normalize();
                float bottom = bottomY - 1f, top = surface + above;
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "SwimmingLessonsTestLedge";
                block.layer = 8;   // Room: the layer the game's floors are on
                block.transform.localScale = new Vector3(3f, top - bottom, 3f);
                Vector3 me = Me.transform.position;
                block.transform.position = new Vector3(me.x, (top + bottom) / 2f, me.z) + dir * (1.5f + Me.thisController.radius + 0.25f);
                block.transform.rotation = Quaternion.LookRotation(dir);
                yield return null;
                Swimmer.TestJumpHeld = true;
                Swimmer.TestPush = dir * 2.5f;
                bool sawClimbing = false;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 10f && Alive && !(Feet > top - 0.1f && Me.thisController.isGrounded && !Swimmer.InWater && !Swimmer.InSand))
                {
                    sawClimbing |= Swimmer.Climbing;
                    yield return null;
                }
                float took = Time.realtimeSinceStartup - t0;
                Fact($"{name}: feet {Feet - top:+0.00;-0.00} vs ledge top, grounded={Me.thisController.isGrounded}, in water={Swimmer.InWater}, in sand={Swimmer.InSand}, climbing seen={sawClimbing}, alive={Alive}, {took:0.0} s");
                Check(Alive && sawClimbing && Feet > top - 0.1f && !Swimmer.InWater && !Swimmer.InSand, name, $"{took:0.0} s");
                Swimmer.TestPush = Vector3.zero;
                Swimmer.TestJumpHeld = false;
                Shot(name);
                yield return new WaitForSecondsRealtime(0.8f);
                Destroy(block);
                if (Alive) Me.TeleportPlayer(dry);
                yield return new WaitForSecondsRealtime(2f);
            }

            /// <summary>LAN host: carries on with the smoke test (no teleports); checks the joiner's purchase reaches it.</summary>
            IEnumerator LanHost()
            {
                Fact($"lan host: need = {Lessons.Swim.Need}, price = {Lessons.Swim.Price}, Owned = {Lessons.Swim.Owned}");
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 90f && !Lessons.Swim.Owned) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                Fact($"lan host: Owned = {Lessons.Swim.Owned} after {Time.realtimeSinceStartup - t0:0} s, credits = {FindObjectOfType<Terminal>()?.groupCredits}, tip '{HUDManager.Instance.tipsPanelHeader.text}'");
                Check(Lessons.Swim.Owned && Lessons.Swim.CanUse, "host_sees_joiner_purchase");
                Check(HUDManager.Instance.tipsPanelHeader.text == Lessons.Swim.Name, "host_unlock_tip_shown");
            }

            IEnumerator Joiner()
            {
                yield return new WaitForSecondsRealtime(3f);
                var l = Lessons.Swim;
                Fact($"joiner heard host = {Lessons.HeardHost}, need = {l.Need} (own setting {Plugin.SwimMode.Value}), price = {l.Price} (own {Plugin.SwimPrice.Value})");
                Check(Lessons.HeardHost, "joiner_heard_host_settings");
                if (Has("--sl-client-free")) Check(l.Need && Lessons.Sand.Need, "host_setting_overrides_joiner");
                var sor = StartOfRound.Instance;
                var term = FindObjectOfType<Terminal>();
                if (l.Need && !l.Owned)
                {
                    int before = term.groupCredits;
                    if (Lessons.UseLgu) { TestLgu.Buy(l.Name); Fact("joiner bought in Lategame Upgrades"); }
                    else if (before >= l.Price) { sor.BuyShipUnlockableServerRpc(l.Id, before - l.Price); Fact($"joiner bought, credits {before}"); }
                    else Fact($"joiner can't afford ({before})");
                }
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 10f && !l.CanUse) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                Fact($"joiner: Owned={l.Owned}, CanUse={l.CanUse}, credits {term.groupCredits}, tip '{HUDManager.Instance.tipsPanelHeader.text}'");
                Check(l.CanUse, "joiner_can_swim_after_buying");
                Check(HUDManager.Instance.tipsPanelHeader.text == l.Name || !l.Need, "joiner_unlock_tip_shown");

                var spot = FindSpot(3.5f, 12f, sor.elevatorTransform.position, 250f, 4f);
                if (spot == null) { Check(false, "joiner_found_deep_water"); yield break; }
                dry = Me.transform.position;
                Me.TeleportPlayer(spot.Bottom + Vector3.up * 0.1f);
                yield return new WaitForSecondsRealtime(0.5f);
                Swimmer.TestJumpHeld = true;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 10f && Eyes < spot.Surface + 0.1f && Alive) yield return null;
                yield return new WaitForSecondsRealtime(2f);
                Fact($"joiner afloat: eyes {Eyes - spot.Surface:+0.00;-0.00}, drowningTimer {sor.drowningTimer:0.00}, alive={Alive}");
                Check(Eyes > spot.Surface && Alive, "joiner_rise_to_surface");
                Shot("joiner-afloat");
                Swimmer.TestJumpHeld = false;
                if (Alive) Me.TeleportPlayer(dry);
                Fact("joiner done");
            }

            void Shot(string what)
            {
                string file = Path.Combine(Paths.BepInExRootPath, $"swimlessons-{++pictures}-{what}.png");
                ScreenCapture.CaptureScreenshot(file);
                Fact($"picture = {Path.GetFileName(file)}");
            }

            static string StoreText(Terminal term)
            {
                try
                {
                    var node = term.terminalNodes.allKeywords.FirstOrDefault(k => k.word == "store")?.specialKeywordResult;
                    return node == null ? null : term.TextPostProcess(node.displayText, node);
                }
                catch (Exception e) { Fact("store text failed: " + e.Message); return null; }
            }

            /// <summary>What the terminal answers to a typed sentence, through the game's own parser.</summary>
            static TerminalNode Typed(Terminal term, string sentence)
            {
                try
                {
                    term.currentNode = null;
                    term.screenText.text = "\n\n" + sentence;
                    term.textAdded = sentence.Length;
                    term.hasGottenVerb = false; term.hasGottenNoun = false;
                    return term.ParsePlayerSentence();
                }
                catch (Exception e) { Fact("typing failed: " + e.Message); return null; }
            }

            /// <summary>The nearest outdoor spot in the game's water whose depth (surface to solid ground) is in range.</summary>
            static Spot FindSpot(float minDepth, float maxDepth, Vector3 near, float radius, float step)
            {
                int mask = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
                Spot best = null; float bestDist = float.MaxValue;
                foreach (var q in FindObjectsOfType<QuicksandTrigger>())
                {
                    if (!q.isWater || q.isInsideWater) continue;
                    var col = q.GetComponent<Collider>();
                    if (col == null || !col.enabled) continue;
                    var b = col.bounds;
                    for (float x = Mathf.Max(b.min.x, near.x - radius) + 0.5f; x < Mathf.Min(b.max.x, near.x + radius); x += step)
                        for (float z = Mathf.Max(b.min.z, near.z - radius) + 0.5f; z < Mathf.Min(b.max.z, near.z + radius); z += step)
                        {
                            float d = Vector2.Distance(new Vector2(x, z), new Vector2(near.x, near.z));
                            if (d >= bestDist || d > radius) continue;
                            var from = new Vector3(x, b.max.y + 0.5f, z);
                            if (!col.Raycast(new Ray(from, Vector3.down), out var top, b.size.y + 1f)) continue;
                            if (!Physics.Raycast(from, Vector3.down, out var ground, b.size.y + 30f, mask, QueryTriggerInteraction.Ignore)) continue;
                            if (ground.point.y > top.point.y) continue;
                            float depth = top.point.y - ground.point.y;
                            if (depth < minDepth || depth > maxDepth) continue;
                            if (Physics.CheckCapsule(ground.point + Vector3.up * 0.5f, ground.point + Vector3.up * 1.9f, 0.4f, mask, QueryTriggerInteraction.Ignore)) continue;
                            best = new Spot { Water = col, Bottom = ground.point, Surface = top.point.y };
                            bestDist = d;
                        }
                }
                return best;
            }
        }
    }

    /// <summary>The test's Lategame Upgrades calls, kept apart so nothing loads its types without it.</summary>
    internal static class TestLgu
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Buy(string name) => MoreShipUpgrades.API.UpgradeApi.TriggerUpgradeRankup(name);

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Listed(string name, int price) =>
            MoreShipUpgrades.Managers.UpgradeBus.GetUpgradeNodes().Any(n => n.OriginalName == name && n.Visible && n.UnlockPrice == price);

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string Describe() =>
            string.Join(", ", MoreShipUpgrades.Managers.UpgradeBus.GetUpgradeNodes().Where(n => n.OriginalName.Contains("Lessons"))
                .Select(n => $"{n.Name} ${n.UnlockPrice} visible={n.Visible} unlocked={n.Unlocked} shared={n.SharedUpgrade}"))
            + $" (of {MoreShipUpgrades.Managers.UpgradeBus.GetUpgradeNodes().Count})";
    }
}
