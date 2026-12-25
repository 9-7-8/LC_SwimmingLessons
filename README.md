# Swimming Lessons

A Lethal Company mod that lets you swim in water, climb out of ditches and float up out of quicksand. In the base game
you wade along the bottom at about a third of your walking speed, steep banks stop you jumping, about 12 seconds with
your head under water kills you, and quicksand never lets go.

## What you get

- **Swim up.** Hold Jump in water to rise to the surface and float with your eyes above the water, so the drowning
  stops. Let go and you sink slowly.
- **Swim faster** than the game's wading: 60% of walking speed by default (the game's own is about 31%). Heavy loot
  still slows you, and you can't sprint in water.
- **Climb out of ditches.** Hold Jump and move into a bank or ledge to rise up to 1.6 m above the water or sand and over
  the edge, even in shallow water where the game won't let you jump.
- **Water breaks your fall.** Drop into deep water and you take no fall damage.
- **Sand Lessons.** Hold Jump in quicksand and you stop sinking and float back up. Let go and you sink again.
- **The crew earns both lessons.** With [Company R&D](https://github.com/9-7-8/company-rnd) each lesson is a research
  project of its own, paid in scrap that floats. Without it, buy them at the terminal: `buy swimming` ($150) and
  `buy sand` ($100). Once earned, everyone gets a tip and the whole crew can do it. Lessons are kept in the save and lost
  when the crew is fired. One setting per lesson makes it free from the start.

## What it needs

- Lethal Company v81, [BepInEx 5](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/) and
  [LethalLib](https://thunderstore.io/c/lethal-company/p/Evaisa/LethalLib/).
- **Everyone in the lobby needs it.** The host's lesson settings and prices count for everyone. The swimming speeds are
  each player's own.
- Works with [Company R&D](https://github.com/9-7-8/company-rnd) (lessons become research),
  [Store Sections](https://github.com/9-7-8/LC_StoreSections) (the store lines get a SWIMMING LESSONS section),
  [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) (settings in game),
  [LobbyCompatibility](https://thunderstore.io/c/lethal-company/p/BMX/LobbyCompatibility/) and Lategame Upgrades
  (Rubber Boots and Oxygen Canisters keep working). Other mods' water counts too when it uses the game's own water
  trigger.

## Settings

In the BepInEx config (`nine78.swimminglessons.cfg`) or LethalConfig's menu.

- `SwimmingLessonsUnlockedBy` / `SandLessonsUnlockedBy` (default `CompanyRnD`): `CompanyRnD` = researched with Company
  R&D, or bought in the store if Company R&D isn't installed. `Store` = bought at the terminal. `Free` = everyone can
  from the start.
- `SwimmingLessonsPrice` (150) / `SandLessonsPrice` (100): the store prices.
- `SwimSpeedPercent` (60), `RiseSpeed` (2.5), `SinkSpeed` (0.8), `ClimbOutHeight` (1.6 m), and `Enabled`.

## Install

Download the zip from the [releases page](https://github.com/9-7-8/LC_SwimmingLessons/releases) and import it in your
mod manager (r2modman or Gale: import local mod), or copy the zip's `BepInEx` folder into the game folder.

## Known limits

- There is no swimming animation: other players see you standing or falling in the water.
- Adding or removing other mods that add store upgrades can move a bought lesson in an existing save. This is true of
  every upgrade added through LethalLib.

## Testing

Tested with automated game runs on rainy March: locked before earning, buying and researching, rising and floating
without drowning, sinking, climbing out, a fall into deep water, floating out of the game's own quicksand, and a
two-copy LAN run where one player buys and both can swim. The newest builds have not been run in the game, including
the store lines in their own section. Not yet played by two people. Flooded weather, water inside a facility and modded
moons' water have not been tested.

## Licence

[GPL-3.0](https://github.com/9-7-8/LC_SwimmingLessons/blob/HEAD/LICENSE). The icon is our own drawing.

Developers: how it works, the patched game methods, the API for other mods and the test runs are in
[DEVELOPERS.md](DEVELOPERS.md) and [TESTING.md](TESTING.md).
