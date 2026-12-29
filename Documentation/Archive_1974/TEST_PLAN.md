# Test Plan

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
| Manual, phone | Touch, speed, lifecycle | Written test case | Each milestone; risky tasks too |
| Player test | Is it understandable and enjoyable? | Observation without helping | M3, M6, M8 |

## 3. Types

| Type | Covers |
|---|---|
| Functional | Movement, camera, animals, missions, bag, characters, save, menus |
| Negative | Invalid areas, missing prerequisites, missing assets, repeated taps, invalid item actions, interruption, no network |
| Performance | FPS, CPU, GPU, memory, loading, battery, heat |
| Android | Screen sizes, touch, lifecycle, low memory, installation, offline |
| Regression | Everything that worked before |

## 4. Devices

| ID | Role | Device | Status |
|---|---|---|---|
| DEV-1 | Baseline phone (≈ 4 GB) | Not available (Q-08) | Needed by M4 |
| DEV-2 | Capable phone | Galaxy S24 Ultra, 12 GB, Android 17 | Not for testing (owner, 2026-12-29) |
| DEV-0 | Android emulator | On the development PC | To be installed; functional tests only, never performance |
| DEV-3 | Different GPU family | Friend's phone | Needed by M8 |
| DEV-4, 5 | Android 10; newest Android | Friends or Play tools | Needed by M12 |

The emulator is useful for screen sizes, but **never** for performance.

## 5. Standard performance test

1. Battery above 80%, not charging, normal room temperature, brightness 50%, flight mode.
2. Restart the phone; wait 5 minutes.
3. Development build, Low quality.
4. Walk the same marked route for 5 minutes (30 minutes for heat).
5. Record average and worst 5% frame time, memory and battery change.
6. Repeat twice; use the middle result.

## 6. Regression set (starts in M2 and grows)

Install and start · walk, run, jump · camera and collision · all buttons · pause and return · one day/night cycle · deer flee, tiger stalks · follow a trail · add, use and drop an item · complete mission 1.1 · save, close, load · characters · offline start.

Maximum length: 45 minutes. Longer sets are not run in practice, so we automate instead.

## 7. Entry and exit

**Start testing:** the build installs and has no Console errors at start.
**Close a milestone:** all Must cases run and passed on DEV-2 (M1–M3) or on DEV-1 as well (from M4); no open Critical or High bug; regression passed; performance recorded.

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
| P2 | Fix in this milestone |
| P3 | Fix before release |
| P4 | Perhaps never |

Every fixed bug gets a test that would have found it.
