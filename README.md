# Swimming Lessons (Lethal Company v81)

Swim in water, climb out of ditches, and float up out of quicksand. In vanilla Lethal Company you can only wade along the bottom of a river or lake at about a third of your walking speed, you can't jump while sliding on a steep bank, with your head under water you drown in about 12 seconds, and once quicksand has you there is no way out. With Swimming Lessons:

- **Hold Jump in water** to rise to the surface and float there, eyes above the water (so the game's drowning stops). Let go and you sink slowly.
- **Swim faster** than wading: 60% of your walking speed by default (the game's own is about 31%). Heavy loot still slows you, and you can't sprint in water.
- **Climb out**: hold Jump while moving into a bank or ledge and you rise up to 1.6 m above the water or sand, over the edge. This works in shallow ditch water too, where the game's sliding stops you jumping.
- **Falls into deep water** are softened: no fall damage once you're in the water.
- **Sand Lessons**: hold Jump in quicksand (the pits Rainy weather leaves, and modded moons' quicksand) and you stop sinking and float back up; let go and you sink again.
- **Both are lessons the crew earns** (on by default): "Swimming Lessons" and "Sand Lessons". Since 0.3.0 (the owner's pack rule "money buys gear, scrap buys progression"): with [Company R&D](https://github.com/9-7-8/company-rnd) installed each is a research project of its own, paid in scrap (floaty scrap). Without Company R&D they're sold in the terminal store as lines of their own (`buy swimming` $150, `buy sand` $100), in a SWIMMING LESSONS section when [Store Sections](https://github.com/9-7-8/LC_StoreSections) is installed, never in the SHIP UPGRADES list (Store Sections can't group that list), and the log warns once. Bought, everyone gets them at once; they're kept in the save and lost when the crew is fired. Everyone gets a tip ("Swimming Lessons: The crew can swim now...") when one is bought. A setting per lesson makes it free (it's then not sold). Lategame Upgrades' menu no longer sells them (0.3.0).

Everyone in the lobby needs the mod (the store upgrades must match on every computer). The host's lesson settings (needed or free, prices) are sent to everyone; the swimming settings are each player's own.

## Settings

| Section | Setting | Default | What it does |
|---|---|---|---|
| General | Enabled | true | Swimming and floating in sand on or off (live) |
| Lessons | SwimmingLessonsUnlockedBy | CompanyRnD | CompanyRnD (default since 0.3.0): a Company R&D research project of its own (`CompanyRnD.Api.AddUnlock("swimminglessons.swim")` by reflection, `IsResearched` decides; not sold); without Company R&D it works as Store, with one log warning. Store: bought first. Free: everyone from the start, not sold. The host's setting counts. A 0.2.x file still on the old default (`Store` under `# Default value: Store`) moves to CompanyRnD once. 0.1.0's `NeedSwimmingLessons = false` becomes Free (the old line is dropped) |
| Lessons | SwimmingLessonsPrice | 150 | Its price (0 to 2000). The host's price counts |
| Lessons | SandLessonsUnlockedBy | CompanyRnD | The same for floating up out of quicksand (`swimminglessons.sand`). The host's setting counts |
| Lessons | SandLessonsPrice | 100 | Its price (0 to 2000). The host's price counts |
| Swimming | SwimSpeedPercent | 60 | Swimming speed, % of walking speed (31 to 100) (live) |
| Swimming | RiseSpeed | 2.5 | Metres per second up while holding Jump (live) |
| Swimming | SinkSpeed | 0.8 | Metres per second down without Jump (live) |
| Swimming | ClimbOutHeight | 1.6 | How far above the water or sand you can climb onto a bank (live) |

All settings show in [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) if it's installed (soft dependency). Lobbies list the mod through [LobbyCompatibility](https://thunderstore.io/c/lethal-company/p/BMX/LobbyCompatibility/) as needed by everyone, minor versions must match (soft dependency).

## How it works

The Company R&D choice (her answer to queue question 39, 2026-12-08) lives in this mod: each lesson is its own project, researched with floaty scrap (Company R&D's `floaty` tag, like the Float Vest). The host sends both modes and prices to each joining player (named message, an int per mode since 0.2.0).

Eight Harmony patches on six game methods: `PlayerControllerB.Update` (prefix + finalizer), `PlayerControllerB.CheckConditionsForSinkingInQuicksand` (postfix), `Terminal.Start` (postfix), `Terminal.TextPostProcess` (prefix), `Terminal.LoadNewNodeIfAffordable` (prefix), `StartOfRound.Start` (postfix) and `StartOfRound.OnDestroy` (prefix).

**Water.** The game's water is a trigger collider with a `QuicksandTrigger` whose `isWater` is set (on March, 200 m boxes named KillTrigger). While you touch it the game keeps it in `PlayerControllerB.underwaterCollider`, slows you (`isMovementHindered`, `hinderedMultiplier *= 1.6`, speed divided by 2 x 1.6) and drowns you while the camera is inside its bounds (`SetFaceUnderwaterFilters`). Swimming Lessons uses that same field: you're in water when your body is inside that collider (`Collider.ClosestPoint`, or the bounds for a non-convex mesh), and the surface is found by a ray down onto the collider at your position. Another mod's water that sets `underwaterCollider` the same way (Liminal Pools' pools, itolib's water zones) counts too. It doesn't add or change any water.

**Swimming** (prefix on `PlayerControllerB.Update`, local player only; the others see you through the game's own position sync):
- In water deeper than 1.1 m at your feet, or while climbing out, the mod sets `fallValue` (the vertical speed the game's own `CharacterController.Move` uses this frame): `RiseSpeed` up while Jump is held, up to where your eyes are 0.35 m above the surface; `-SinkSpeed` without Jump. While swimming it starts each frame from its own last speed, because the game sets `fallValue` to -7 whenever you stand on the bottom and again the moment you leave it without a jump (`isFallingNoJump`): starting from the game's value pinned a swimmer to the bottom. A real fall into water slows to the swim speed within a fraction of a second. `fallValueUncapped` stays above -20 and `takingFallDamage` is cleared, so there's no fall damage in water.
- Speed: for that frame `hinderedMultiplier` is set to 1 / (2 x SwimSpeedPercent) and `movementHinderedPrev` to 1, so the game's own speed code gives SwimSpeedPercent of your speed (carry weight included; sprinting is off while hindered, as in the game). Never slower than you'd already move there: Lategame Upgrades' Rubber Boots lower or clear the water's slow-down, and then they win. The finalizer on `Update` puts `hinderedMultiplier` back right after, so the water trigger's own bookkeeping is never changed.
- Climbing out: Jump held and either moving into something solid (rays at knee and chest height, the game's `collidersAndRoomMaskAndDefault`) or sliding on a steep bank: you may rise up to `ClimbOutHeight` above the water or sand, and your movement carries you over the edge. A climb keeps going once your feet leave the water or sand.
- Not while dead, on a ladder, in a special animation or an enemy's grab, in the elevator, on a vehicle, with jetpack controls or typing in chat.

**Sand** (postfix on `PlayerControllerB.CheckConditionsForSinkingInQuicksand`, which only the quicksand and water triggers and the game's own sinking update ask): while the local player holds Jump, has Sand Lessons, and isn't in water, the answer is "no". The game then does the rest itself: it stops the sinking and tells the other players (`StopSinkingServerRpc`), brings `sinkingValue` back down at its own 0.75 a second, and lifts the slow-down. If the player is in quicksand, quicksand wins over water (March's water boxes reach under the ground, so a pit below the water line is inside one). A climb out of a pit is found with a small overlap around the feet (`Physics.OverlapCapsuleNonAlloc`, trigger colliders with a `QuicksandTrigger` that isn't water).

**The lessons in the store** ([LethalLib](https://thunderstore.io/c/lethal-company/p/Evaisa/LethalLib/) `Unlockables.RegisterUnlockable`, `StoreType.ShipUpgrade`): two `UnlockableItem`s with `unlockableType = 1`, `spawnPrefab = false` and no prefab, so nothing appears in the ship. The game's own code does the rest: the terminal's buy and confirm pages, `BuyShipUnlockableServerRpc` (credits, `hasBeenUnlockedByPlayer` on every player), `SyncShipUnlockablesClientRpc` for players who join later, the save (`UnlockedShipObjects`) and `ResetUnlockablesListValues` when the crew is fired.
- `Terminal.Start` postfix: adds the exact words `swimming` and `sand` to the terminal's buy and info verbs (the parser's prefix matching would otherwise read `buy swimming` as `switch`), and puts the host's prices on the buy pages. LethalLib's SHIP UPGRADES line is always off (`RegisteredUnlockable.disabled`, which only hides that line; the buy words stay).
- `Terminal.TextPostProcess` prefix (0.3.0): a lesson that's sold and not yet bought gets its own line straight after `[buyableItemsList]` (`\n* Swimming Lessons  //  Price: $150`). With Store Sections (soft dependency, 0.2.0 or later) `AddSection("SWIMMING LESSONS", ..., 605)` and `SetSection` put both lines in that section (after FUN, before Pegasus); without it they end the item list.
- `Terminal.LoadNewNodeIfAffordable` prefix: buying a lesson that isn't sold only says why and charges nothing.

**Host settings:** on `StartOfRound.Start` a client sends a named message (`nine78.swimminglessons.ask`); the host answers with who controls swimming and each lesson's need and price (`nine78.swimminglessons.settings`), and sends them again when it changes them. Handlers are removed on `StartOfRound.OnDestroy`. The tip (`HUDManager.DisplayTip`) shows on every player the moment a lesson turns on; loading a save that already has it shows nothing.

**For other mods** (`SwimmingLessonsMod.Api`): another mod can decide who controls swimming: `ControlledBy` = `SwimmingLessons` (default), `Free` (everyone can, nothing sold) or `OtherMod` (`OtherModUnlocks(lessonName)` decides; nothing sold). The host's choice is sent to everyone. [Modpack Harmonizer](https://github.com/9-7-8/LC_ModpackHarmonizer) uses it when Company R&D is installed too (its setting `SwimmingUnlockedBy`: Swimming Lessons, Company R&D's Float Vest research, or free).

**Checked against the other mods in our test pack** that touch water or quicksand (decompiled 2026-12-08): Lategame Upgrades (Rubber Boots, Oxygen Canisters: handled above, both still work; since 0.3.0 the lessons aren't in its menu), FairAI (replaces the quicksand trigger's code but still asks `CheckConditionsForSinkingInQuicksand`), DawnLib (adds custom surfaces to that check: our postfix runs after), Liminal Pools and itolib (own water, see above), Company R&D (Float Vest slows sinking and air loss: works on top), and mods that reset the sinking or water state when they teleport you (Emergency Dice, SnowyLib, SCP-106, CustomItemBehaviourLibrary, LCGoldScrapMod, UsualScrap): nothing to do.

**Known limits.** No swimming animation: other players see you standing or falling in the water. The lessons are found by name, but saves store upgrades by their place in the game's list, which LethalLib fills in mod load order: adding or removing other mods that add store upgrades can move them (true of every LethalLib upgrade).

## Testing

0.3.2 (2026-12-25): code clean-up only (named constants, comments); built, **not run in the game**.

0.3.1 (2026-12-24): built and checked in code only; **not run in the game**. No change in behaviour: `Lesson.Id` remembers the upgrade's place in `unlockablesList.unlockables` and checks that entry's name before trusting it (it searched the whole list with `FindIndex` and a new delegate up to five times a frame for a lesson sold in the store), `Lessons.All` is one array made in `Register` (it was a new array on every read, once a frame from `Watch`), and the nine settings are bound with `SaveOnConfigSet` off and saved once. To check: one `--swimlessons-test` run without Company R&D (the Store path: `unlockables_registered`, the terminal checks, buying, and the bought tip all go through `Id`).

0.2.0 (2026-12-08): solo on rainy March with Company R&D 0.7.0 and `--sl-crd` (both lessons on CompanyRnD): locked until researched, research unlocks both, not sold in the store, then every swim and sand check (run 1: 17 of 18, the game's quicksand spot it picked never sank the player, so `sand_float_up` couldn't pass; run 2: 18 of 18). Without Company R&D, `--sl-crd` falls back to the store with one warning: all 21 checks pass. Two copies over LAN: the joiner hears the host's settings, buys, both see it, the joiner floats; 0 differences.


A Debug build has a game test (`SelfTest/`, never in a release build: the packager decompiles the DLL and refuses test code). With Modpack Builder's smoke test on March (`--mb-moon=March --swimlessons-test --sl-weather=Rainy`) it finds deep water near the ship and one of the game's own quicksand pits, and holds Jump by code. See [TESTING.md](TESTING.md) for every run.

## Building

`python -I tools/package_release.py` builds in Release, checks there's no test code in the DLL, and writes `release/Swimming_Lessons-<version>.zip` (Thunderstore layout). References: the game's Managed folder, LethalLib, LethalConfig and LobbyCompatibility from a mod profile (`-p:GameManaged=... -p:Pack=... -p:PathMap=<repo>=.` are passed on to `dotnet build`).

## Licence

MIT. Icon: our own drawing (`tools/make_icon.py`).
