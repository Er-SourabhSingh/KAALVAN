# Test Cases

Full steps exist for M1–M3. For later milestones, the acceptance criteria in each spec are the planned checks; steps are written when that spec is approved. Results go in `TEST_EXECUTION_REPORT.md`, never here.

Type: F functional, N negative, P performance, A Android. Where: PC, Phone, Auto.

## M0: Two-day prototype

`TC-00.01` to `TC-00.10` follow the acceptance criteria in SPEC-00 one to one, and are run in the Android emulator (TC-00.08 is Blocked until there is a test phone). Negative case `TC-00.20`: press Home while moving, then return; expected: no stuck input or crash.

## M1: Foundation

| ID | Type | Where | Steps | Expected |
|---|---|---|---|---|
| TC-01.01 | F | PC | Open Unity Hub → Installs → selected version → modules | Android Build Support, SDK/NDK and OpenJDK listed |
| TC-01.02 | F | PC | Open `Game\`; look at Console and Graphics settings | No errors; URP asset active |
| TC-01.03 | F | PC | Open Unity, close it, run `git status`; add a test `.png`, run `git lfs ls-files` | No generated folders; image is in LFS |
| TC-01.04 | F | PC | Clone into a new folder and open in Unity | Opens without errors |
| TC-01.05 | N | PC | In a `Core` script, refer to a `UI` class | Compile error; remove afterwards |
| TC-01.06 | F | PC | Compare Player Settings with architecture §17 | All equal |
| TC-01.07 | F | PC | Change quality level three times | Render scale and shadow distance match the table |
| TC-01.08 | F | Phone | Start the APK | Boot, then test scene |
| TC-01.09 | F | Phone | Look at the overlay; repeat with a release build | Visible in development, missing in release |
| TC-01.10 | F | PC | Use the build menu command | Versioned APK in `Builds` |
| TC-01.11 | A | Phone | Install; start; leave running for 10 minutes | Start ≤ 10 s, no crash |
| TC-01.12 | A | PC | Check the APK with Android's 16 KB alignment tool | All libraries pass |
| TC-01.20 | P | Phone | Standard test on the empty scene, 5 minutes | Reaches the FPS cap; values recorded |
| TC-01.21 | N | Phone | Install a newer build over the old one | Updates without uninstalling |

## M2: Player

| ID | Type | Where | Steps | Expected |
|---|---|---|---|---|
| TC-02.01 | F | Auto | Send "move forward" with no device | Player moves |
| TC-02.02 | F | Auto | Hold each speed for 5 s, straight and diagonal | Within 5% of target |
| TC-02.03 | F | PC | Start, stop, turn 180° repeatedly | Times as specified; smooth |
| TC-02.04 | F | Auto | Jump; press again in the air | Peak 0.9–1.1 m; no second jump |
| TC-02.05 | F | PC | Jump just after an edge and just before landing | Both work |
| TC-02.06 | F | PC | Walk all ramps and steps; try to jump up 50° | ≤ 45° and ≤ 0.35 m work; others do not |
| TC-02.07 | N | PC | Run into each wall from 8 directions for 5 s | No passing, no sticking |
| TC-02.08 | F | Phone | Move for 2 minutes at 30 and at 60 FPS | No shaking |
| TC-02.09 | F | PC | Turn fully; look up and down to the limits | Limits −35° and +60° |
| TC-02.10 | N | PC | Back into walls, corners, slopes | Never sees inside an object |
| TC-02.11 | F | PC | Watch each movement from the side | Correct animation |
| TC-02.12 | N | Auto | Enter the hole out of the world | Returned within 1 s |
| TC-02.20 | N | Auto | Repeat TC-02.02 and 02.04 at 15 FPS | Same results |
| TC-02.21 | N | PC | Jump under the low ceiling | No sticking |
| TC-02.22 | P | Phone | Profile 2 minutes of running | < 1 ms; no garbage per frame |

## M3: Mobile controls

| ID | Type | Where | Steps | Expected |
|---|---|---|---|---|
| TC-03.01 | A | PC | Device Simulator at 5 sizes from UI §6 | Nothing cut off |
| TC-03.02 | F | PC | Measure targets in dp | ≥ 48 dp, gaps ≥ 8 dp |
| TC-03.03 | F | Phone | Touch 10 places in the left 40% | Joystick appears there |
| TC-03.04 | F | Phone | Push 5%, 40%, 90%, then use RUN | Still, walk, jog, run |
| TC-03.05 | A | Phone | Drag 3 cm on two resolutions | Same angle ± 5% |
| TC-03.06 | F | Phone | Move + look + jump for 60 s | No stuck or swapped input |
| TC-03.07 | F | Phone | Tap each button 20 times | 20 reactions, 20 actions |
| TC-03.08 | F | Phone | Stand between two objects, look at each | Correct one with verb |
| TC-03.09 | N | Phone | Tap a one-time object 10 times quickly | Triggered once |
| TC-03.10 | F | Phone | Pause in the air for 30 s, resume | Continues exactly |
| TC-03.11 | A | Phone | Back in game, in pause, quickly 5 times | As specified; app stays open |
| TC-03.12 | A | Phone | Home, call, screen lock, recent apps while moving | Pause is shown; no stuck input |
| TC-03.13 | F | Phone | Change sensitivity, close, start | Value kept |
| TC-03.20 | N | Phone | Slide a finger from joystick to right half | Still joystick |
| TC-03.21 | N | Phone | Put 5 or more fingers on the screen | No error, no stuck input |
| TC-03.22 | A | Phone | Turn the phone 180° | HUD adjusts |
| TC-03.23 | P | Phone | Profile the HUD while dragging | < 1 ms, ≤ 15 batches |

## Later milestones

One case per requirement: `TC-04.01`–`TC-04.12`, `TC-05.01`–`TC-05.14`, `TC-06.01`–`TC-06.13`, `TC-07.01`–`TC-07.14`, `TC-08.01`–`TC-08.16`, `TC-09.01`–`TC-09.11`, `TC-10.01`–`TC-10.14`, `TC-11.01`–`TC-11.14`, `TC-12.01`–`TC-12.14`.

Negative cases already identified:

| ID | Situation | Expected |
|---|---|---|
| TC-04.20 | Player pushes against every border for 5 minutes | Cannot leave |
| TC-05.20 | Tiger's target becomes unreachable | Gives up; no freezing |
| TC-06.20 | Print texture is missing | Placeholder and logged error |
| TC-07.20 | Drop more than the player owns | Refused; nothing changes |
| TC-07.21 | Use and drop the same item at once | Only one happens |
| TC-08.20 | Enter a mission area without prerequisites | Nothing starts |
| TC-08.21 | Phone storage is full while saving | Message; old save intact |
| TC-08.22 | Save file edited by hand or cut in half | Backup loads |
| TC-08.23 | Leave the mission area at every objective | Can be continued |
| TC-09.20 | Save names an unknown character | Default used |
| TC-10.20 | Network lost at every stage of joining | Clear message; back to menu |
| TC-11.20 | 10 other apps open, then play | No crash |
