# SPEC-07: Survival and Inventory

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M7 | SPEC-06 `Verified` | n/a |

## 1. Goal
Preparation matters. The player plans trips; the game does not nag.

## 2. Scope
**In:** health, stamina, hunger, thirst, backpack, quick slots, first aid, fall and animal damage, camp (rest, cook), failure sequence.
**Not in:** crafting trees, illness, temperature, trading, saving at camp (M8).

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-07.01 | Four stats exist with limits | Must | No value ever goes below 0 or above its maximum |
| R-07.02 | Running and jumping use stamina | Must | From full, running lasts 12.5 s ± 5%; recovery starts after 1.5 s |
| R-07.03 | Hunger and thirst follow game time | Must | Empty after 96 and 48 real minutes; stopped in pause |
| R-07.04 | Empty needs have the effects in GDD §11 | Must | Thirst never reduces health below 10% |
| R-07.05 | Backpack has 20 slots and 20 kg | Must | Adding too much is refused with a reason and nothing is lost |
| R-07.06 | Items stack correctly | Must | 7 + 5 with stack size 10 gives 10 + 2 |
| R-07.07 | Items can be used, moved, assigned and dropped | Must | Each works by touch; important items cannot be dropped |
| R-07.08 | Quick slots | Must | 4 slots; the number updates; empty ones are clear |
| R-07.09 | First aid takes time | Must | 3 s; interrupted by damage without using the item |
| R-07.10 | Water can be collected | Must | River water needs boiling; unboiled water restores thirst but costs a little health |
| R-07.11 | Camp allows rest and cooking | Must | Sleeping moves time 1–8 h with the correct effect on needs; refused if a predator is near |
| R-07.12 | Failure returns the player to camp | Must | Items lost ≤ 20% of supplies; never evidence, tools or progress |
| R-07.13 | Story difficulty turns off hunger and thirst | Should | Values and icons are hidden |
| R-07.14 | Rules are tested automatically | Must | Unit tests for R-07.01 to R-07.06 pass |

## 4. Starting values
Health 100, stamina 100, run cost 8/s, recovery 12/s, jump cost 10. Fall damage from 4 m, deadly from 12 m. Bandage +25, first-aid kit +60. Canteen 3 uses.

## 5. Design notes
Architecture §10. `Inventory` and `SurvivalStats` contain no Unity code.

## 6. Edge cases
Item used twice in one frame · picking up with a full bag · damage while sleeping · death while falling · item removed from the game data but present in the bag.

## 7. Open questions
Does play-testing find hunger interesting or annoying?

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
