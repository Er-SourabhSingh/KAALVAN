# Test Plan

Updated for the 1907 game; the 1974 version is in `Archive_1974/`.

## 1. Principles

- Each requirement has at least one test case with the same number: `R-02.04` → `TC-02.04`.
- **Only an executed test can be `Passed`.** Each result needs a date, build, device and tester.
- A PC test does not replace a phone test.
- AI can write tests and run automatic ones where tools allow. It cannot feel a joystick or a hot phone; the owner does those.

Results: `Not Run`, `Passed`, `Failed`, `Blocked`, `Not Applicable`.

## 2. Test levels

| Level | Tests | Tool | When |
|---|---|---|---|
| Unit | Pure rules: inventory, needs, missions, saves | Unity Test Framework, EditMode | Before each commit |
| Integration | Player moves, animal reacts, mission advances | PlayMode | Before closing a task |
| Manual, PC | Looks, feel, flow | Written test case | Each task |
| Manual, phone | Touch, speed, lifecycle | Written test case | Each stage; risky tasks too |
| Player test | Is it understandable and enjoyable? | Observation without helping | Stages 1, 2, 3 and 5 |

## 3. Types

| Type | Covers |
|---|---|
| Functional | Movement, camera, hunting, cartridges, heartbeat, tracking, animals, missions, dialogue, save, menus |
| Negative | Invalid areas, missing prerequisites, missing assets, repeated taps, invalid item actions, interruption, no network |
| Historical | Dates, objects, animals and places against the evidence labels |
| Performance | FPS, CPU, GPU, memory, loading, battery, heat |
| Android | Screen sizes, touch, lifecycle, low memory, installation, offline |
| Regression | Everything that worked before |

## 4. Devices

| ID | Role | Device | Status |
|---|---|---|---|
| DEV-1 | Baseline phone (≈ 4 GB) | Not available yet; must be borrowed (Q-08) | Needed in stage 1 |
| DEV-2 | Capable phone | Galaxy S24 Ultra, 12 GB, Android 17 | Allowed for testing (owner, 2026-12-29); proves High only |
| DEV-0 | Android emulator | On the development PC | Installed; functional tests only, never performance |
| DEV-3 | Different GPU family | Friend's phone | Needed in stage 4 |
| DEV-4, 5 | Android 10; newest Android | Friends or Play tools | Needed in stage 7 |

The emulator runs our build at about 3 FPS. It can prove that the game starts, buttons work and nothing crashes. It **never** proves speed or feel.

## 5. Standard performance test

1. Battery above 80%, not charging, normal room temperature, brightness 50%, flight mode.
2. Restart the phone; wait 5 minutes.
3. Development build, Low quality.
4. Walk the same marked route for 5 minutes (30 minutes for heat).
5. Record average and worst 5% frame time, memory and battery change.
6. Repeat twice; use the middle result.

## 6. Regression set (grows with each stage)

Install and start · walk, run, crouch, climb · camera · all buttons · pause and return · read a sign · animal notices and flees · head, heart and body hits · cartridge count through save and reload · heartbeat on and off · one mission from start to end · offline start.

Maximum length: 45 minutes. Longer sets are not run in practice, so we automate instead.

## 7. Entry and exit

**Start testing:** the build installs and has no Console errors at start.
**Close a stage:** all Must cases run and passed on DEV-1; no open Critical or High bug; regression passed; performance recorded.

## 8. Bug levels

| Severity | Meaning |
|---|---|
| Critical | Crash, lost save, cannot continue |
| High | Main feature broken, no workaround |
| Medium | Problem with a workaround |
| Low | Cosmetic |

| Priority | Meaning |
|---|---|
| P1 | Fix now |
| P2 | Fix in this stage |
| P3 | Fix before release |
| P4 | Perhaps never |

Every fixed bug gets a test that would have found it.
