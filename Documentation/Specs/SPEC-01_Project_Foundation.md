# SPEC-01: Project Foundation

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| In Review | M1 | D-01 to D-14, Q-01, Q-02 | n/a |

## 1. Goal
Prove that this PC, this Unity version and this phone work together, before any game content exists. Everything later depends on it.

## 2. Scope
**In:** installation, project, Git, Android settings, quality levels, boot scene, first build.
**Not in:** player, terrain, menus, online services.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-01.01 | Unity 6.7 LTS with Android Build Support, SDK/NDK and OpenJDK is installed | Must | **When** Unity Hub → Installs is opened, **then** the version and all Android modules are listed |
| R-01.02 | A URP project exists in `c:\KAALVAN\Game\` | Must | **When** it is opened, **then** the Console shows no errors and URP is the active pipeline |
| R-01.03 | Git ignores generated files and stores large files with LFS | Must | **When** `git status` runs after opening Unity, **then** `Library`, `Temp`, `Logs`, `obj` and builds do not appear; a test `.png` is listed by `git lfs ls-files` |
| R-01.04 | The code is backed up to a private remote | Must | **When** it is cloned into a new folder, **then** the project opens without errors |
| R-01.05 | Folders and assembly definitions follow architecture §2 | Must | **Given** `Core`, **when** its code tries to use `UI`, **then** it does not compile |
| R-01.06 | Android settings follow architecture §17 | Must | IL2CPP, ARM64 only, min API 29, target API 36, landscape, ASTC are visible in Player Settings |
| R-01.07 | Low, Medium and High quality levels exist | Must | **When** the level changes, **then** render scale and shadow distance match architecture §3 |
| R-01.08 | `Boot` starts first and loads the test scene | Must | **Given** any scene is open in the Editor, **when** the build starts, **then** `Boot` runs first and the test scene appears |
| R-01.09 | Development builds show FPS, frame time and memory | Must | Values are visible and update twice per second; they are missing in a release build |
| R-01.10 | One menu command makes a build | Should | **When** `KAALVAN → 2. Build Android APK` is chosen, **then** a versioned APK appears in `Game\Builds\` |
| R-01.11 | The APK installs and runs on the test phone | Must | It starts within 10 s and runs for 10 minutes without a crash |
| R-01.12 | The app supports 16 KB memory pages | Must | **When** the APK is checked with Android's alignment tool, **then** all native libraries pass |

## 4. Starting values

| Item | Value |
|---|---|
| Company / product | To be decided (D-13) |
| Package name | **Permanent after publishing.** Temporary value `com.kaalvan.prototype` until the title is final |
| Version | `0.1.0`, code `1` |
| Test scene | Ground plane, 10 cubes, one directional light |

## 5. Design
- Services start from `GameBootstrap` in the `Boot` scene. In M1 it only loads the next scene and sets the frame rate.
- The FPS display is one small component in `Core`, active only in development builds.
- Scripts in M1: `GameBootstrap`, `PerformanceOverlay`, `AndroidBuilder` (Editor only). Nothing else.

## 6. Edge cases

| Case | Expected |
|---|---|
| Phone not detected | Written checklist: cable, USB debugging, driver, authorisation |
| First IL2CPP build is very slow | Normal; written down as the reference time |
| Unity 6.7 has a blocking bug | Record it, then test 6.3 LTS and decide at gate G1 |
| Path or disk problems | Check at least 40 GB free before installing (estimate) |

## 7. Performance
The empty test scene should hold the 60 FPS cap on Low. If it does not, the phone or setup has a problem.

## 8. Owner steps in Unity
Written while doing SPEC-00, which already covers installation and the first build. SPEC-01 then completes what the prototype skipped.

## 9. Open questions
Git host (recommended: GitHub private repository)

## 10. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First version | No |
