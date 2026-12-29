# SPEC-00: Two-Day Prototype

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| In Progress | M0 (29–30 December 2026) | D-01 | Owner, 2026-12-29 |

## 1. Goal
By the end of 30 December, an APK running in the Android emulator in which the player walks through a small forest by touch, follows deer tracks and finds the deer. It answers one question: **is following tracks fun?**

This is not the finished game and does not replace M1–M12.

## 2. Scope
**In:** 300 × 300 m forest, third-person player, touch controls, one deer herd, footprints, one tiny mission.
**Not in:** realistic models, tiger attack, village, river, day/night, survival, inventory, saving, shooting, menus, character selection, multiplayer, Play Store release.

**Look:** simple placeholder shapes made by our own editor scripts. This avoids downloads and licence checks. It will *not* look realistic; fog and light give the mood.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-00.01 | An APK installs and starts in the emulator | Must | Starts and runs for 10 minutes without a crash |
| R-00.02 | The player walks, runs and jumps by touch | Must | Joystick, camera drag, Run and Jump work together for 60 s without stuck input |
| R-00.03 | A 300 × 300 m forest with hills, trees, rocks and fog | Must | The player cannot leave it or fall through |
| R-00.04 | Deer graze, notice the player and flee | Must | Walking close or running nearby makes them flee; standing still far away does not |
| R-00.05 | A footprint trail leads to the herd | Must | A trail of ≥ 100 m with no gap > 10 m ends within 30 m of the herd |
| R-00.06 | Prints can be examined | Must | A button within 2.5 m shows animal, direction and age |
| R-00.07 | One mission: "Find the herd without scaring it" | Must | Shows objective, success or failure, and can be restarted |
| R-00.08 | Smooth on a real phone | Deferred | Average ≥ 60 FPS over 5 minutes, FPS shown on screen. Cannot be judged in an emulator; waits for a test phone |
| R-00.09 | Forest sound and footsteps | Could | Only CC0 files with a register row |
| R-00.10 | A tiger seen in the distance after success | Could | It appears and leaves; no attack |

## 4. Order and stop points

| When | Work | Stop point |
|---|---|---|
| Day 1, first | Install Unity; create project; Git; **scene runs in the emulator** | R-00.01. Nothing else starts before this works |
| Day 1, then | Player and touch controls on a flat plane | R-00.02 in the emulator |
| Day 2, first | Forest; deer | R-00.03, R-00.04 |
| Day 2, then | Footprints; mission; final APK | R-00.05 to R-00.07 |
| Day 2, last 2 hours | Testing and fixing only | No new features |

**If time runs out, cut in this order:** R-00.10, R-00.09, R-00.08 tuning, hills, herd size (one deer is enough).

## 5. Who does what

| AI | Owner |
|---|---|
| All C# scripts | Install Unity Hub, sign in, accept the licence, install the editor |
| Editor scripts that build scenes and settings automatically | Open the project; run one menu command |
| Command-line builds and error fixing where the PC allows | Approve the emulator download |
| Record results | Play in the emulator and report what happens |

The slowest parts are the Unity download, first import and first Android build, not writing the code. Their length depends on the internet connection and this PC, so it is not promised here.

## 6. Design
Follows the architecture: input separate from `PlayerMotor`, animals as a small state machine, numbers in data assets. **The scripts are written to be kept and extended**; the scene and placeholder shapes are thrown away. Shortcuts taken are listed in the development log.

## 7. PC limits

| Fact | Effect |
|---|---|
| i5-8350U, 4 cores | Slow first import and build |
| Intel UHD 620, no separate graphics card | Expect low FPS in the Editor and emulator; use a small window. This says nothing about phone speed |
| 16 GB RAM, about 11 GB already in use | Close browser tabs and other apps before opening Unity |
| 66 GB free of 238 GB | Enough to start; keep at least 25 GB free |

## 8. Open questions
None blocking.

## 9. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First version, after the owner set a two-day limit | Yes, 2026-12-29 |
| 2026-12-29 | Tests move from the S24 Ultra to the Android emulator, because the owner said it is not a testing phone. R-00.08 deferred | Owner asked for the emulator, 2026-12-29 |
