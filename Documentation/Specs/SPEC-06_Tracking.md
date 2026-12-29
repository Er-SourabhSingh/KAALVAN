# SPEC-06: Tracking and Investigation

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M6 | SPEC-05 `Verified` | n/a |

## 1. Goal
The player becomes a detective of the forest. This is the most distinctive system in the game.

## 2. Scope
**In:** footprints, other signs, Focus mode, crouching, sign details, living and mission trails, plaster casts, area markers, sign journal.
**Not in:** Evidence Board theories (M8), rain (M8), skills.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-06.01 | Animals leave prints on soft ground | Must | Prints on earth and mud, none on rock; direction and gait match movement |
| R-06.02 | Species can be recognised by shape | Must | Testers separate deer and tiger prints without text |
| R-06.03 | Signs age | Must | Fresh, hours old and old look different, and match game time |
| R-06.04 | Focus mode helps, but does not solve | Must | Highlights signs within 6 m only and not through walls; movement is limited to crouching speed |
| R-06.05 | Examining gives information | Must | Species, direction and age are shown in ≤ 3 short lines |
| R-06.06 | Repeated examining is safe | Must | Second time: shows the text, gives no second reward |
| R-06.07 | Mission trails always work | Must | A 300 m trail has no gap > 15 m and does not depend on where animals walked |
| R-06.08 | Living trails lead to the animal | Must | **Given** a fresh trail, **when** it is followed, **then** it ends at the animal or on hard ground |
| R-06.09 | At least five sign types | Must | Prints, scat, scratches, broken branch, fur or blood |
| R-06.10 | Mission marker shows an area | Must | Circle of ≥ 30 m; exact point only with the accessibility option |
| R-06.11 | Plaster cast | Should | Takes 5 s, can be cancelled, uses one kit, adds one evidence item |
| R-06.12 | A lost trail can be found again | Must | After 90 s without a sign, a subtle hint is offered |
| R-06.13 | Performance | Must | ≤ 60 visible prints, ≤ 0.5 ms CPU, stable memory over 60 minutes |

## 4. Starting values
Fresh < 2 game hours; recent < 12; old < 48; then removed. Print spacing 1.5 m. Crouch speed 1.0 m/s.

## 5. Design notes
Architecture §8. Check early whether URP decals or simple flat meshes are cheaper on the phone.

## 6. Edge cases
Two trails cross · prints at tile borders · sign on a steep slope · trail through water · list of 300 is full.

## 7. Open questions
Decals or meshes · how blood is shown for the content rating.

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
