# SPEC-05: Wildlife AI (Deer and Tiger)

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M5 | SPEC-04 `Verified`, decision Q-06 | n/a |

## 1. Goal
Two believable species. A player who learns their behaviour can predict them.

## 2. Scope
**In:** chital herd, tiger, senses, needs, territory, navigation, animation, debug view, simple contact consequence.
**Not in:** other species, shooting, darts, cubs, real health damage (M7).

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-05.01 | Deer graze, walk, drink and rest | Must | Each is seen during one watched game day |
| R-05.02 | Deer see the player | Must | **Given** clear view at 40 m by day, **when** the player walks, **then** they are alert within 2 s |
| R-05.03 | Animals hear noise | Must | Running at 30 m alerts deer; standing still does not |
| R-05.04 | Wind carries scent | Should | Approach from upwind is noticed at least twice as far away as from downwind |
| R-05.05 | Alarm spreads in the herd | Must | One deer calls; the rest are alert within 1.5 s; the call is audible to the player |
| R-05.06 | Deer flee and recover | Must | They run ≥ 80 m along walkable ground, and are calm again after 60–120 s |
| R-05.07 | The tiger patrols its territory | Must | It stays inside for 95% of one game day |
| R-05.08 | The tiger stalks before charging | Must | Every charge is preceded by ≥ 5 s of noticeable warning |
| R-05.09 | The tiger can lose or refuse the player | Must | Breaking sight for 20 s, using fire or facing it at distance can end the hunt |
| R-05.10 | The tiger hunts deer | Should | Seen at least once in 3 game days |
| R-05.11 | Animals do not get stuck | Must | 20 animals over 1 accelerated game day: none motionless for > 60 s without reason |
| R-05.12 | Animation fits movement | Must | No sliding or freezing noticeable within 20 m |
| R-05.13 | Senses are visible to developers | Must | A debug view shows state, sight, hearing and needs; missing in release builds |
| R-05.14 | Performance | Must | 12 full animals: ≤ 4 ms CPU on the baseline phone |

## 4. Starting values

| | Chital | Tiger |
|---|---|---|
| Walk / run | 1.2 / 13 m/s | 1.4 / 14 m/s (max 5 s) |
| Sight range / angle | 50 m / 300° | 60 m / 200° |
| Night sight | 50% | 100% |
| Hearing factor | 2.0 | 1.5 |
| Personal distance | 25 m | 15 m |

**Player noise radius:** still 0, crouched 3 m, walking 8 m, jogging 14 m, running 20 m, rifle 250 m. Heard distance = radius × hearing factor.

## 5. Design notes
Architecture §7. The tiger is faster than the player, so escape must depend on behaviour, never on speed. "Unfair" deaths are a bug.

## 6. Edge cases
Player stands in a flee path · herd against a river · tiger and player at the ranger post · unreachable target · sudden time change by sleeping.

## 7. Open questions
Tiger asset (Q-06) · how strong should attacks be before health exists? (Proposal: screen effect and return to camp.)

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
