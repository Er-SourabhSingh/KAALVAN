# SPEC-12: Release

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M12 | SPEC-11 `Verified` | n/a |

## 1. Goal
A signed, tested build that Google Play accepts, plus an APK for direct sharing.

## 2. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-12.01 | No open Critical or High bugs | Must | `BUG_REPORTS.md` shows none |
| R-12.02 | Full regression run on the release build | Must | Every Must case has a recorded result |
| R-12.03 | At least 5 different phones | Must | Includes 2 GPU families, Android 10 and the newest version |
| R-12.04 | Signed AAB and APK | Must | Both install, and an update keeps saves |
| R-12.05 | Signing key is safe | Must | Two backups tested; not in Git |
| R-12.06 | Current Play rules are met | Must | Target API, 16 KB pages and size are rechecked that week |
| R-12.07 | Licences and credits | Must | Every asset has a register row; credits are visible in the game |
| R-12.08 | Privacy policy and data safety form | Must | Match what the app really does |
| R-12.09 | Content rating | Must | Honest answers about hunting and violence |
| R-12.10 | Store page | Must | Real game screenshots only; no concept art presented as gameplay |
| R-12.11 | Title cleared | Must | D-13 closed; permanent package name set |
| R-12.12 | Closed test | Must | ≥ 12 testers for 14 continuous days, if the account needs it |
| R-12.13 | Staged release | Should | 10% → 50% → 100% while watching crashes |
| R-12.14 | Development tools removed | Must | No debug view, FPS display or cheats |

## 3. Quality goals after release
Crash-free sessions ≥ 99%. App-not-responding rate below Google Play's bad-behaviour limit (check the current value).

## 4. Open questions
Countries · languages · price (Q-07) · support contact address.

## 5. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
