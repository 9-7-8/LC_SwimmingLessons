# Changelog

## 0.3.2
- Code clean-up; no change in behaviour.

## 0.3.1
- Lighter on the game, nothing changes in play. The check for whether the crew has bought a lesson ran several times a frame and searched the game's whole list of ship upgrades each time (well over 100 entries in a big pack); it now remembers where each lesson is in that list. The two lessons are also no longer put in a new list every frame.
- The settings file is written once at start-up instead of once per setting.

## 0.3.0
- Changed: with Company R&D installed the lessons are Company R&D research by default (each its own project, paid in floaty scrap): `SwimmingLessonsUnlockedBy` and `SandLessonsUnlockedBy` now default to CompanyRnD. A settings file still on the old default (Store) moves to CompanyRnD once; set Store again to buy them with Company R&D installed.
- Changed: when they're bought (no Company R&D, or set to Store) they're lines of their own in the store's item list, `* Swimming Lessons  //  Price: $150` and `* Sand Lessons  //  Price: $100`, in a SWIMMING LESSONS section with Store Sections, and no longer in the SHIP UPGRADES list. `buy swimming` and `buy sand` work as before; a purchase is still saved with the ship, shared with everyone and lost when the crew is fired.
- Without Company R&D the log warns once that the lessons are sold in the store instead.
- Removed: the lessons are no longer sold in Lategame Upgrades' menu (lessons bought there in an old save have to be bought again).

## 0.2.1
- Loads faster in big packs. Looking up other mods' types no longer searches every type of every loaded mod each time.

## 0.2.0
- New: research the lessons with Company R&D. `SwimmingLessonsUnlockedBy` and `SandLessonsUnlockedBy` are Store (default, as before), Free, or CompanyRnD: each lesson becomes a Company R&D research project instead of a store item. Without Company R&D, CompanyRnD sells them in the store and says so once in the log.
- Changed: these replace `NeedSwimmingLessons` / `NeedSandLessons`; a lesson you had made free stays free.

## 0.1.0
- First release: swim (hold Jump to rise and float), swim faster than wading, climb out of water onto banks and ledges, no fall damage in deep water.
- Sand Lessons: hold Jump in quicksand to stop sinking and float back up; climb out of pits.
- Swimming Lessons ($150) and Sand Lessons ($100) are bought first by default: ship upgrades in the store, or in Lategame Upgrades' menu when it's installed. A setting per lesson makes it free. The host's lesson settings count for everyone.
- Works with other mods' water (Liminal Pools, itolib) and with Lategame Upgrades' Rubber Boots. Lets Modpack Harmonizer hand swimming to Company R&D or make it free.
- LethalConfig and LobbyCompatibility support.
