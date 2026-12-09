# Testing

Game test: Debug build + Modpack Builder's smoke test (`run.sh <profile> --mb-moon=March --mb-stay=200 --swimlessons-test [--sl-weather=Rainy]`) and two-copy LAN test (`lan.py run MP-SL <out> --mb-moon=March --mb-lan-nodie --swimlessons-test`), with Blame Finder and the Core essentials (Lategame Upgrades is one; "without Lategame Upgrades" runs take only that folder out). Lines in the log start `SL FACT` / `SL PASS` / `SL FAIL`. Rainy weather is forced so the game's own quicksand pits are there.

| Date | Version | Run | Result |
|---|---|---|---|
| 2026-12-08 | 0.1.0 dev | 1, store | Store, lock, buy, tip passed. Failed: `buy swimming` read as `switch`; rising (the player stayed on the bottom); the climb checks passed falsely on a drowned player |
| 2026-12-08 | 0.1.0 dev | 2, Lategame Upgrades | Both lessons in LGU's menu, not the store; buy and tip pass. Still stuck on the bottom |
| 2026-12-08 | 0.1.0 dev | 3, LGU, with a diagnostic log | Cause found: the game resets the vertical speed to -7 when you leave the ground without a jump |
| 2026-12-08 | 0.1.0 dev | 4, LGU | Rise, float, sink, fall pass. Climbing out stopped at the surface (the feet left the water) |
| 2026-12-08 | 0.1.0 dev | 5, LGU | Both climbs pass. The test's own quicksand (a copied water box) never sank anyone |
| 2026-12-08 | 0.1.0 dev | 6, LGU | Same; the copied box also killed the player (March's water box is a kill trigger) |
| 2026-12-08 | 0.1.0 dev | 7, LGU, Rainy | The game's own pits, but the teleported player wasn't sinking (the game reads the ground at each footstep) |
| 2026-12-08 | 0.1.0 dev | 8, LGU, Rainy | All 17 pass |
| 2026-12-08 | 0.1.0 dev | 9, store, Rainy | Store lines and `buy swimming`/`buy sand`/`buy swimming lessons`/`info sand` pass; sand float died (the pit wasn't found) |
| 2026-12-08 | 0.1.0 dev | 10, store, Rainy | The pit lay on rock (no sinking there in the game) |
| 2026-12-08 | 0.1.0 dev | 11, store, Rainy | Sand float died: the game's isUnderwater stays set after a teleport out of water |
| 2026-12-08 | 0.1.0 dev | 12, store, Rainy | Sand float passes; the locked check picked a pit on a slope |
| 2026-12-08 | 0.1.0 | 13, store, Rainy | All 21 pass |
| 2026-12-08 | 0.1.0 | 14, LGU, Rainy | All 17 pass |
| 2026-12-08 | 0.1.0 | 15, + Company R&D 0.6.2 + Modpack Harmonizer, default | Harmonizer part loads, Swimming Lessons decides; sand float died: the pit was below March's water line, inside the water box |
| 2026-12-08 | 0.1.0 | 16, + CRD + Harmonizer, SwimmingUnlockedBy = CompanyRnD | All 12 pass: lessons hidden in LGU's menu, locked without the Float Vest, unlocked once it's researched, then swimming and sand work |
| 2026-12-08 | 0.1.0 | 17, + CRD + Harmonizer, Free | All 11 pass |
| 2026-12-08 | 0.1.0 | 18, + CRD + Harmonizer, default | All 17 pass |
| 2026-12-08 | 0.1.0 | LAN 1, LGU | All pass: the joiner hears the host's settings, buys in LGU's menu, the host sees it, both get the tip, the joiner floats. 0 differences between host and client |
| 2026-12-08 | 0.2.0 | CRD 1, Company R&D 0.7.0, no LGU/Harmonizer, `--sl-crd` | 17 of 18: crd_locked_before_research and crd_research_unlocks pass; sand_float_up fails because the game's quicksand it picked (85 m from the ship) never sank the player (0.00) |
| 2026-12-08 | 0.2.0 | no CRD, `--sl-crd` (falls back to Store) | All 21 pass, one warning |
| 2026-12-08 | 0.2.0 | CRD 2 (rerun) | All 18 pass |
| 2026-12-08 | 0.2.0 | LAN 2, Core essentials | All pass; the joiner hears the host's modes; 0 differences, 0 reparent errors |

Every run: 0 "Only the server can reparent" errors; nothing in Blame Finder's reports from Swimming Lessons (only LethalLevelLoader's `globalTimeSpeedMultiplier` line, a vanilla NullReferenceException in `IngamePlayerSettings`, and a Manticoil off the nav mesh).
Not tested: two people playing; Flooded weather; water inside a facility; modded moons' water and quicksand; Liminal Pools; the plain store route in a LAN run.
