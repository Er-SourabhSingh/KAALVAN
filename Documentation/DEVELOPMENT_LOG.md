# Development Log

One entry per working session, newest first: what was done, what was learned, what is next, hours spent.

## 2027-01-02: Visible signs (SPEC-30)

**Done**
- Twelve signs that can be seen on the ground in M05, M09 and M10. After LOOK the view goes close to the sign and comes back.
- M05 ends with a small puzzle: put the signs in order. A wrong order costs nothing.

**Learned**
- Pictures found again what the numbers did not: white squares, and his own body in front of the sign.
- The time limits of the checks were made for a faster PC. They are now 25 to 30 minutes.

**Known gaps**
- `StoryCheck` stopped once at the first sign of M05 and passed the next time. The cause is not proved.
- Nobody has played the signs by hand. They are not in APK build 8.

**Next**
- Phone test, then the rest of M09 and M10 (SPEC-31).

## 2027-01-02: Meat and Trust in full (SPEC-29)

**Done**
- M04 in two parts: the long shot over a measured valley, and the return to Pali. Martini-Henry, lying down, smoke, a pine that always stands at the same place.
- The project was set up on a second PC with 4 GB of memory.

**Learned**
- On that PC the game runs at 1 FPS in the checks. Unity moves the game on by 0.33 s at most in one frame, so a check that waits in real seconds gives up too early. `AbilityCheck` now counts as the game does.
- The pictures found what the numbers did not: the ghooral were too small, the smoke drifted aside, and his chest was in the ground.

**Known gaps**
- Going on from the pine after the last cartridge was not tried. Nobody has played M04 by hand.
- The APK with M04 (build 8) has not been started on a phone.

**Next**
- Phone test, then models of tracks, blood, beads and cloth for M05, M09 and M10.

## 2026-12-31: Animals, shots, work and life in Pali (SPEC-25, SPEC-26, SPEC-27)

**Done**
- Seven new animal models from two scripts that reuse the skeleton of the barking deer; hens have their own.
- One list of living things (`Targets`) for every bullet. It replaces three different rules.
- Free roaming with work, purse, store, hunger, meat and talk. `RoamCheck` plays all of it.

**Learned**
- A test that names no animal in its message cost time: the buffalo pushed her muzzle into the ground, and the cow was changed first.
- Animals that walk through a door block it for the player. They are not solid while they are on their way.
- Two shots at one goat were paid twice. Found by reading, not by a test.

**Known gaps**
- He does not move his hand to his mouth when he eats. No sleep, no night, no voices.
- Shot wild animals come back only when Pali is entered again.
- Nothing of this has been seen on a phone.

**Next**
- M04, "Meat and Trust": the ghooral for it exist now.

## 2026-12-31: Menu, map, climbing, houses (SPEC-24)

**Done**
- Menu, saving, settings, button pictures, app icon, small and large map, solid world, climbing, jump, rooms. `AbilityCheck` plays all of it.
- Two cows and two more people in the village.

**Learned**
- An automatic check that says "ok" is not enough: aiming from the tree passed all points while the player saw only his own coat. The picture showed it.
- A plane that cuts a sleeve goes through the waist too.

**Known gaps**
- Children were tried and dropped; the village has grown-ups only.
- No voices, no night. The byre doors never open. The tigress's mouth does not open, and her growl is a house cat.
- Waistcoats look torn at the back. Twelve of 14 missions are not built.
- Nothing of this has been seen on a phone.

**Next**
- The rest of M02 and M03, then the next missions.

## 2026-12-31: The village and "Closed Doors"

**Done**
- SPEC-23 written and built. `village.py` makes houses, doors, spring, straw, wheat and small things by rules; four new CC0 textures.
- `VillagePlan` holds the whole plan in one place: levels, walls, free areas, ways through gates and doors. `VillageMood` is the fear, `VillageCourse` the mission; both without scene objects.
- `VillageLife` directs ten people; `ClosedDoors` connects them with fire, words, rifle and sounds.

**Learned**
- Unity numbers the parts of a mesh in the order in which the faces come. The roof got the material of the dark room until the faces were sorted.
- The ground has one point each metre and the terraces are turned by 12 degrees, so a bank showed in front of the walls. The drop now lies a little behind the wall.

**Known gaps**
- No cattle, children, voices or night. The byre doors never open.
- People do not walk round the player or each other. They run to the fields and home.
- Ten people have only six different bodies, so R-21.02 is not met everywhere.
- One field takes about 60 to 80 seconds in the automatic run, longer than planned; the owner should say if this is too long.
- Nobody from Kumaon has checked houses, words or work. The plan of the village is reconstructed.
- Not seen on a phone.

**Next**
- The rest of M02 and M03: the night by the road, and the search for tracks.

## 2026-12-31: The first people

**Done**
- `people.py` makes six people from MakeHuman bodies and our own period clothes. `corbett_bake.py` and `corbett_moves.py` now work for them too.
- `Villager` animates one person; `HuntPeople` places and directs them in the last hunt. A third open strip on the slope makes the beaters visible.
- The code is on GitHub (public repository, branch `master`). The author e-mail in all commits was changed first, at the owner's wish.

**Learned**
- Placing people by height alone put them behind trees and one in the tigress's way. A picture from the player's own place showed it.
- A long skirt must follow the shins below the knee; with the thighs alone it sank 30 cm into the ground when she squatted.

**Known gaps**
- The waistcoats look torn at the back of the shoulder. Skirt hems lie up to 16 cm in the ground when squatting; the test allows this.
- People walk in straight lines and do not avoid trees. They have no voices; the beat is still the calculated sound.
- The rule about people in the line of fire has no test yet.
- Women's clothes have no jewellery; nobody from Kumaon has checked the clothes.
- Not seen on a phone.

**Next**
- The village sample of SPEC-21: one stone house and yard, a field edge, people at fear 90, 50 and 10.

## 2026-12-30: The last hunt

**Done**
- Owner: work down the whole checklist to the final game (D-28). SPEC-22 written and built, except the people (T-2207).
- `HuntCourse` holds the order of the steps, `HitRules` the hits, `Magazine` the cartridges; `LastHunt` connects them with the tigress, sounds and words. `Gunman` holds and aims the gun.
- `HuntCheck` plays the whole hunt on the PC, loses once on purpose and takes pictures.

**Learned**
- A check that aims at the same wrong point as the rule proves nothing. The tigress file was saved lying down, but the heart was measured for standing, so it hung in the air above her. The check reported only deadly hits. The pictures showed it. There is now a test against the real body.
- Look at the picture as the player would: the gun hid the tigress. The eye is now further behind the gun and the view is narrower (19 degrees).
- The 25 m height data has false pits along the stream. The ground there now differs up to 4 m from the source (SPEC-20).

**Known gaps**
- The tigress does not open her mouth. Her growls are a slowed house cat.
- The beaters' shouts are calculated; the cicadas were recorded in France. No sound has been judged by ear.
- The Tahsildar and the beaters have no bodies. No vibration.
- The menu screen itself has not been photographed, only its background. Leaving the hunt by the Menu button was not tested.
- Not seen on a phone. Whether a person finds the aiming fair is unknown.

**Next**
- Village people and the Tahsildar (SPEC-21, T-2207).

## 2026-12-30: Barking deer

**Done**
- Owner approved Corbett. The deer (T-2105) is an adult male, 7,598 triangles on Medium and High and 2,582 on Low. The plan for other animals is 3,000 to 6,000; phone measurement decides.
- `KakarSenses` holds the rules for sight, sound, scent and fear. `KakarBrain` decides, `KakarMoves` animates and sets four feet on the slope, `KakarVoice` makes the bark by calculation.
- The wind is fixed for now: up the hill, towards the west and a little north.
- The chital of the prototype stays only in the prototype scene.

**Learned**
- Blender's automatic bone weights failed without stopping the script. Our own weights by distance work. Always read the "unweighted" number in the report.
- Do not run Blender while the Android build runs: memory was full and small commands took minutes.
- Fear fades during a run, so the deer did not bark afterwards. Found in the numbers of `GorgeCheck`, corrected.

**Known gaps**
- The skin folds at the hip in the fastest part of the run and a little in the walk. No fur shells. Lying down, eating leaves from bushes and pairs are missing.
- Grass and fern do not hide Corbett from the deer; trunks, rocks and ground do.
- Nothing in the scene shows the wind to the player yet.
- The shape, the sense ranges and the sound come from general knowledge, not from measurements or a recording.
- Not seen on a phone.

**Next**
- Owner judges the deer. After the OK: one next part, chosen by the owner.

## 2026-12-30: Corbett

**Done**
- MPFB (MakeHuman for Blender) installed after the owner agreed; checksum and licence checked.
- Body, clothes, moustache, hat and bag built by `corbett.py`; cloth folds from a cloth simulation. `corbett_bake.py` makes one mesh and one picture atlas, `corbett_moves.py` the movements.
- 18,715 triangles on Medium and High, 7,486 on Low. This is above the 10,000 planned for main people; phone measurement decides.
- `GaitBlend` and `PersonMoves` mix the movements by speed and set both feet on the slope.
- Owner: build one thing at a time. SPEC-21 (village people) drafted, waiting.

**Learned**
- Coat and shorts must share the same bone weights where they overlap, or the shorts come through.
- Test the whole bake at a tiny picture size first; two long bakes were lost to one selection mistake.

**Known gaps**
- Moustache, blue eyes, hat and coat are usual for the time, not documented for 1907.
- Nothing in his hands yet. The rifle belongs to stage 2. No blinking, no jump or landing movement.
- Not seen on a phone.

**Next**
- Owner judges Corbett. After the OK: barking deer (T-2105).

## 2026-12-29: The gorge can be walked

**Done**
- Owner approved the grey walk. Face, stripes and fur painted by script; video `Game/Previews/tigress_coat_01.mp4`.
- Scene `Gorge.unity` with its own setup (`GorgeSetup`) and picture check (`GorgeCheck`). 34 of 34 tests pass.
- An animal trail follows one height across the slope, because the real side is about 30 degrees steep.

**Known gaps**
- The person is still the prototype placeholder. The tigress turns at the trail ends without an animation, and her feet do not adapt to bumps.
- No water, birds, steps or forest sound yet. Trees change shape suddenly between detail levels.
- Far hills have no single trees. Speed on a phone is unknown. The app does not start in the emulator (BUG-0006), so it has not run on Android at all yet.

**Next**
- Owner judges face, fur and the gorge. Then the phone test, Corbett (T-2104) and barking deer (T-2105).

## 2026-12-29: Stage 1 begins

**Done**
- Blender 4.5.10 LTS installed for this user, checksum verified.
- Grey tigress in three rounds: first looked like a hyena; shorter muzzle, round ears, thicker legs and an even mesh fixed it.
- Heartbeat rules and 9 tests; all 28 tests pass.

**Next**
- Owner judges the walk. Then the ground of G3 (T-2101) and the prototype on the S24 Ultra.

## 2026-12-29: Planning the 1907 game

**Done**
- Read the whole chapter and two gazetteers in scans; listed 47 events; gave each a mission.
- Made nine maps from real ground heights.
- Wrote or replaced all planning documents.
- Rebuilt the prototype APK with the fixes for BUG-0002 and BUG-0004; **not installed or retested yet**.

**Learned**
- The chapter has no machan and no gun shop, so both belong in free roaming, marked as fiction.
- Chital never lived in the hills; the prototype deer must be replaced.
- The exact places of Pali, Dudpokra and the gorge are not proven.

**Next**
- Owner reads the plan and answers D-17 to D-26. No implementation before that.

## 2026-12-29: First run in Unity and in the emulator

**Done**
- Installed Unity 6000.7.1f1 with Android tools, and the Android emulator (Android 14, `kaalvan`).
- The project opens, 19 of 19 tests pass, the APK builds (about 25 to 29 minutes) and runs in the emulator.
- Added `PlayCheck`, which plays the scene on the PC and saves pictures in `Logs/PlayCheck`.
- Removed packages Unity had added by itself, including Analytics and In-App Purchasing.

**Learned**
- Unity 6.7 no longer builds for x86-64 Android. The emulator translates the ARM64 APK, which is slow.
- See BUG-0001 to BUG-0005.

**Next**
- Rebuild, retest BUG-0002 and BUG-0004, then play the whole mission.

## 2026-12-29: Planning

**Done**
- Checked the workspace: `c:\KAALVAN` was empty and not a Git repository.
- Adopted specification-driven development at the owner's request.
- Researched Unity versions, Google Play rules and asset licences; sources are in `DECISIONS_AND_ASSUMPTIONS.md`.
- Wrote the planning documents and 12 specs.

**Learned**
- Unity 6.7 LTS is only weeks old, so M1 includes a real-phone check and a fallback.
- No suitable free tiger was found in a first search; this is the largest asset risk.

**Not done**
- No Unity installation and no assets.
- Asset sources marked "No" in the inventory were not verified.

**Later the same day**
- Owner gave PC and phone details and approved the main decisions, with a limit of two days for a first result.
- Checked the PC: 66 GB free; Git, Git LFS and Java present; Unity, Blender and Android tools not installed.
- Wrote SPEC-00.

**Prototype code (after approval of SPEC-00)**
- Wrote all prototype scripts and `Game/Tools/build.ps1`. Unity is not installed, so they have **not** run in the engine.
- Pre-check outside Unity: scripts compile, and the logic tests pass. Editor scripts were checked for syntax only. UI, input and URP parts were compiled against small stand-ins, so errors there are still possible.
- Found and fixed: a class name clash (`Compass`, now `Bearing`), and half of each footprint facing the ground.
- Package versions in `manifest.json` are guesses until Unity 6.7 resolves them.

**Shortcuts to replace later**
- Own simple camera instead of Cinemachine (M2); own steering instead of NavMesh (M5); old UI Text instead of TextMeshPro (M3).
- The world is built from simple shapes at start; one scene instead of Boot + World.
- Target API is "highest installed", not fixed to 36.

**Next**
- Owner installs Unity; then run the build script and fix what appears.

**Hours:** not recorded
