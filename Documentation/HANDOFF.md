# Handoff: What Is Done and What Is Left

**Written:** 31 December 2026, version 0.3.0 (build 7). **Changed:** 2 January 2027, M04 is built in full; APK build 8 has it.
**For:** whoever continues, a person or an AI assistant, without having seen the earlier work.

## 1. Where the project stands

The whole story can be played from mission 0 to mission 13. Three missions are in their full form. Eleven are a simple first form: walk, look, talk, wait, shoot.

**The game has never been started on a real phone.** Every check so far ran in the Unity editor on the development PC. The gorge app also did not start in the emulator (BUG-0006). A test on the phone comes before anything else.

| Part | State |
|---|---|
| M03 Closed Doors, M11 The Beat | Full form |
| M04 Meat and Trust | Full form (SPEC-29), checked on the PC only |
| M00, M01, M02, M05 to M10, M12, M13 | Simple form (SPEC-28) |
| Free roaming: work, money, store, hunger, talk, map | Built (SPEC-26, SPEC-27) |
| Animals, and shots that kill people and animals | Built (SPEC-25) |
| Menu, saving, map, jumping, climbing, houses | Built (SPEC-24) |
| Voices, Hindi, release | Not started |

The APK is not in Git. It is on the development PC: `Game/Builds/KAALVAN-gorge.apk`, about 100 MB, arm64, Android 10 or newer.

## 2. What is left, in this order

Hours are rough guesses from the speed so far, for an AI assistant with a person who judges the result. They are not a promise.

| # | Work | Guess | Done when |
|---|---|---|---|
| 1 | **Phone test** on the S24 Ultra, then on a phone with 4 GB. Owner installs the APK and sends a screenshot with the FPS (top left) | Owner | FPS, memory and start-up are written in TEST_EXECUTION_REPORT |
| 2 | Repair what the phone shows. BUG-0006 is open, BUG-0007 is not checked | 3–6 h | The game starts and runs steadily on both phones |
| 3 | M04 Meat and Trust in full (T-2803): built | Owner | Played by hand on a phone; retry after the last cartridge tried |
| 4 | The other eleven missions in full, one by one | 20–30 h | See section 3 |
| 5 | Bait and machan in the forest, sold in the store; only in free roaming (T-2604) | with 6 and 7: 5–8 h | Can be bought, placed and used |
| 6 | Movements for eating and drinking (T-2704) | | No more plain kneeling |
| 7 | Night and evening light, sleep (T-2704) | | Better than the first moonlight of M02 |
| 8 | Hindi text (D-25). Test first that Hindi letters are drawn correctly | 2–3 h | Every text can be shown in Hindi |
| 9 | Voices (T-2310) | Blocked | Needs volunteers with signed permission |
| 10 | Release: signing key, store page, content rating, closed test | Not estimated | Costs a store fee, so **ask the owner first** |

Small things the owner should arrange: a second phone (T-2010), a Kumaoni reader and a history reader for all texts (T-2011), facts about the .500 rifle (T-2012).

## 3. What each simple mission still needs

SPEC-28 holds the short list. The goal for each is the table in MISSION_DESIGN.

| Mission | Missing |
|---|---|
| M00 A Promise | Camp fire in Malani, office in Naini Tal |
| M01 Four Marches | Dhari, Mornaula, Devidhura; six porters; making camp |
| M02 The Road by Moonlight | Visible moon, sitting against the tree, night sounds, false alarms, lighting the fire |

| M05 What the Ravine Says | Six signs one can see: broken branch, leaves, pug marks, drag mark, blood, cloth; putting them in order |
| M06 The Woman Who Lost Her Voice | Her own model and gestures; her hut |
| M07 Three Days | Changing daylight; a tree as a lookout |
| M08 Twenty Men | Longer road, up to thirty people, drawn pictures for the travellers' tale |
| M09 The Wrong Tracks | Bungalow, calf, leopard and tiger tracks to compare, lantern at dusk |
| M10 Blue Beads | Visible trail, beads, pool, falling earth, 30-foot rock |
| M12 Torches | A crowd, torches at night, carrying her up the hill |
| M13 The Voice | The skin, her gestures, a final scene |

Today all "Look" signs are only words. Models of tracks, blood, beads and cloth would improve M05, M09 and M10 together, so they are a good first shared step now.

## 4. Rules that must not be broken

- **Specification first.** Write or change a spec in `Documentation/Specs/` before code. The next free number is SPEC-31.
- **No money.** Paid tools, assets or fees only after the owner says yes. Check every licence before an asset is used, and list it in ASSET_INVENTORY.
- **Honest tests.** Never write "Passed" for something that was not run.
- **The story follows the chapter.** All words are newly written; no sentence is copied from the book.
- Victims are people: no body in detail, no trophy pose. The tigress is seen clearly only in M11 and M12.
- **No child models**, in no part of the game.
- No multiplayer. Bait, machan and store belong only to free roaming. No hunger in the story missions.
- It must also run on phones with 4 GB of memory.
- The repository is public. Commit only with the private Gmail address that is set in the local Git settings, never with an office address. Commit at each finished part, then push to `master`.
- The owner writes Hinglish and wants short answers. Documents are in simple English.

## 5. How to work on it

**Tools:** Unity 6000.7.1f1 with Android support, Blender 4.5.10 (portable), Node 24, ffmpeg, Git LFS.

Only one Unity may use the project at a time. Close the editor before starting a command. From the project folder, with `Unity` as the path of `Unity.exe`:

```
Unity -batchmode -projectPath Game -logFile Game/Logs/x.log <one of the lines below>
```

| Purpose | Arguments | Time |
|---|---|---|
| Scene and data again, after new models | `-quit -executeMethod Kaalvan.Editor.GorgeSetup.Run` | up to 6 min |
| EditMode tests (135) | `-runTests -testPlatform EditMode -testResults <full path>/tests.xml` | 3 min |
| Told missions | `-executeMethod Kaalvan.Editor.StoryCheck.Run` (part: `-taleFrom 4 -taleTo 4`) | 5 min |
| Free roaming | `-executeMethod Kaalvan.Editor.RoamCheck.Run` | 4 min |
| M03 | `-executeMethod Kaalvan.Editor.VillageCheck.Run` | 9 min |
| M11 | `-executeMethod Kaalvan.Editor.HuntCheck.Run` | 4 min |
| Walk in the gorge | `-executeMethod Kaalvan.Editor.GorgeCheck.Run` | 2 min |
| Menu, saving, jumping, climbing | `-executeMethod Kaalvan.Editor.AbilityCheck.Run` | 5 min |
| APK | `-quit -buildTarget Android -executeMethod Kaalvan.Editor.AndroidBuilder.BuildGorge` | about 20 min |

The checks write lines that begin with `GORGECHECK` into the log, and most save pictures in `Game/Logs/`. An `ArgumentOutOfRangeException` from the editor's own search is harmless. Do not change C# files while a check or build runs.

**APK on a PC with 4 GB:** Unity's last step, Gradle, runs out of memory ("daemon disappeared"). Everything before it is kept. Go to `Game/Library/Bee/Android/Prj/IL2CPP/Gradle/launcher` and run the `java.exe` of Unity's OpenJDK: `-classpath <AndroidPlayer>/Tools/gradle/lib/gradle-launcher-9.3.1.jar org.gradle.launcher.GradleMain "-Dorg.gradle.jvmargs=-Xmx1536m -XX:+UseSerialGC" -Dorg.gradle.workers.max=2 -Dorg.gradle.parallel=false assembleRelease`. It takes about 4 minutes. Then copy `build/outputs/apk/release/launcher-release.apk` to `Game/Builds/KAALVAN-gorge.apk`.

**Where things are** (`Game/Assets/_Project/Scripts/`)

| File | Role |
|---|---|
| `App/GorgeBootstrap.cs` | Starts everything; chooses the mode; saving and loading |
| `App/Tales.cs` | Words, places and steps of the twelve simple missions. **Change the story here** |
| `App/Teller.cs` | Plays those steps |
| `App/ClosedDoors.cs`, `App/LastHunt.cs` | M03 and M11 |
| `App/Roaming.cs` | Free roaming |
| `App/SaveGame.cs` | Save file and the list of missions |
| `App/VillageLife.cs`, `App/VillageHerd.cs`, `App/VillageTalk.cs` | People, animals and talk in Pali |
| `Gameplay/Village/VillagePlan.cs` | All places in Pali |

When a mission gets its full form: write its own component as M03 and M11 have, give it a new `GameMode` at the **end** of the list (old save files keep the number), and take the tale out of `Tales.cs`. If the step system is enough, add new kinds of steps to `Teller.cs` instead.

Models are made by the scripts in `Game/ArtSource/`; see the README there. The `.blend` files of Corbett and the eight people are copied into that folder on the development PC. They are not in Git, but `corbett.py` and `people.py` can make them again.

## 6. Last results

With M04, 2 January 2027, on a second PC: see the newest rows of TEST_EXECUTION_REPORT. That PC has 4 GB of memory and runs the checks at about 1 FPS, so they take two to five times as long as in the table above.

Before M04, 31 December 2026, on the code of the 0.3.0 APK: 133 of 133 EditMode tests; StoryCheck, RoamCheck, VillageCheck, HuntCheck and GorgeCheck with 0 errors. AbilityCheck last passed earlier that day, **before** the story missions were added, so run it again.

StoryCheck puts the player at each place. It proves that the missions can be finished, not that the walking, aiming or difficulty feels right.

## 7. First step for the next session

1. Ask the owner for the phone screenshot and FPS.
2. If the game does not start or is slow, repair that first.
3. Otherwise build the visible signs of SPEC-30 (tracks, blood, beads, cloth) for M05, M09 and M10.
