# Bug Reports

Severity and priority are defined in `TEST_PLAN.md` §8.

Status: `New` → `Confirmed` → `In Progress` → `Fixed` → `Verified`; or `Won't Fix`, `Duplicate`, `Cannot Reproduce`.
A bug becomes `Verified` only after a retest recorded in the execution report.

## Index

| ID | Title | Severity | Priority | Status | Found in |
|---|---|---|---|---|---|
| BUG-0001 | Development build crashes at start in the emulator (`SIGILL`, thread `Profiler.Dispat`) | Major | Medium | Fixed for the emulator: it uses a build without the profiler. Not checked on a phone | 0.0.1 development |
| BUG-0002 | `SphereCollider` is stripped from the build: 87 errors in the log at start, no visible effect | Minor | Medium | Fixed in code (`link.xml`), retest pending | 0.0.1 emulator |
| BUG-0003 | Whole emulator froze about 90 s after the game started with Vulkan (seen once) | Major | Medium | Workaround: `-force-gles30`. Cause suspected to be the Intel UHD 620 driver, not proven | 0.0.1 emulator |
| BUG-0004 | The joystick is invisible until touched | Minor | Medium | Fixed in code, retest pending | 0.0.1 |
| BUG-0005 | First Editor picture has wrong colours; later ones, and the emulator, are correct | Minor | Low | New | Editor |
| BUG-0006 | Gorge app does not start in the emulator. Vulkan: "Unable to initialize the Unity Engine Graphics API". OpenGL: `SIGILL` in `Loading.Preload` (seen once) | Major | High | Open. The emulator's ARM translation is suspected, not proven; needs a real phone | Gorge, first build |
| BUG-0007 | The gorge was built in one step, so a touch while loading could make Android close the app | Major | High | Fixed in code: work is split into parts of about 30 ms, with a loading screen. Not checked on a phone | Gorge, first build |
| BUG-0008 | A jump is lost when the picture rate is low | Major | High | Verified in the Editor (0.93 m in the check). Not checked on a phone | SPEC-24 |
| BUG-0009 | Aiming from a tree shows only dark cloth, then leaves | Major | High | Verified in the Editor by picture: he crouches in the fork, the eye is further out, leaves in front of it open | SPEC-24 |
| BUG-0010 | The women's bodices were cut open at the waist, skin showed | Major | High | Verified by picture (`Evidence/2026-12-31/25`) | SPEC-21 |

## Template

```
### BUG-0001: Short title
- Environment:        build, device, Android version, quality level
- Preconditions:
- Steps to reproduce: 1. … 2. … 3. …
- Expected result:
- Actual result:
- How often:          e.g. 3 of 5 times
- Severity / Priority:
- Status:
- Evidence:           screenshot, video or log
- Related:            R-xx.xx, TC-xx.xx
- Cause and fix:      (after fixing)
- New test:           TC-xx.xx
```
