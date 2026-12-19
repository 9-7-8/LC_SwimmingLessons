# Changelog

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
