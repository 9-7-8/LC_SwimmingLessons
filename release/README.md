# Swimming Lessons

**Stop drowning in ditches. Stop dying in quicksand. Learn to swim.**

Fell into March's river? Stuck at the bottom of a water ditch on a modded moon, wading at a crawl while the clock (and your air) runs out? Stepped into a quicksand pit after the rain and watched yourself sink? In Lethal Company you can't swim: you walk along the bottom at a third of your speed, the banks are too steep to jump up, 12 seconds with your head under water kills you, and quicksand never lets go.

**Swimming Lessons** fixes that, and makes it something the crew earns:

- **Swim up.** Hold Jump in water to rise to the surface and float with your head above water. No more drowning while you look for a way out.
- **Swim faster** than the game's slow wading (60% of walking speed by default; heavy loot still slows you).
- **Climb out of ditches.** Hold Jump and move into a bank or ledge to pull yourself out, even in shallow water where the game won't let you jump.
- **Water breaks your fall.** Drop into deep water and you won't take fall damage.
- **Sand Lessons.** Hold Jump in quicksand and you float back up instead of sinking to your death.
- **Buy the lessons** at the terminal (`buy swimming`, $150, and `buy sand`, $100) and the whole crew learns. They're ship upgrades like the others: kept in your save, lost when you get fired. **Got Lategame Upgrades?** Then the lessons are in its upgrade menu instead. Don't want to pay? One setting per lesson makes it free from the start.

Everyone in the lobby needs the mod. The host's prices and lesson settings count for everyone. All settings are in LethalConfig if you have it.

Playing with Company R&D? Set a lesson to **CompanyRnD** and your crew researches it at a robot instead of buying it.

## Settings
- **SwimmingLessonsUnlockedBy** / **SandLessonsUnlockedBy** (Store): Store = bought first; Free = everyone can from the start; CompanyRnD = researched with Company R&D (bought in the store if Company R&D isn't installed).
- **SwimmingLessonsPrice** (150) / **SandLessonsPrice** (100): the prices.
- **SwimSpeedPercent** (60), **RiseSpeed** (2.5), **SinkSpeed** (0.8), **ClimbOutHeight** (1.6 m).

## Testing
Tested with automated game runs on March, with and without Lategame Upgrades (see the collapsed table below): locked before buying, buying, rising and floating without drowning, sinking, climbing out onto a ledge and out of shallow ditch water, a fall into deep water, sinking in the game's own rainy-weather quicksand and floating back out, and a two-player LAN run where one player buys and both can swim. Not yet played by two people.

<details><summary>Every test run</summary>

| Date | Setup | Result |
|---|---|---|
| 2026-12-08 | One player, March, rainy, with Lategame Upgrades | All 17 checks pass |
| 2026-12-08 | One player, March, rainy, without Lategame Upgrades (store) | All 21 checks pass |
| 2026-12-08 | With Company R&D and Modpack Harmonizer, each of its three choices | All pass |
| 2026-12-08 | Two copies over LAN: the second player buys | Both have it; the buyer floats |
| 2026-12-08 | 0.2.0 with Company R&D, lessons set to CompanyRnD | Locked until researched, then swim and sand work (one run's sand spot never sank; the rerun passed all) |
| 2026-12-08 | 0.2.0 without Company R&D, set to CompanyRnD | Sold in the store instead, one warning; all 21 checks pass |
| 2026-12-08 | 0.2.0, two copies over LAN | Both have it; the buyer floats; 0 differences |

</details>

Source, how it works and every test run: [github.com/9-7-8/LC_SwimmingLessons](https://github.com/9-7-8/LC_SwimmingLessons).
