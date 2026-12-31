# SPEC-26: Free roaming: work, pay and the store

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved to build | 4 | SPEC-25 | Direction approved with D-19. The owner asked on 2026-12-31 how money and cartridges are earned. He has not yet read this detailed spec |

**Everything here is fiction (F).** The real Corbett took no money for the tigress, and no gun store in Pali is recorded.

## 1. Goal
After the story the player can live in Pali: do work for the village, earn a little money, buy cartridges, and go hunting with counted shots.

## 2. The flow
Work for the village → annas → the store → cartridges or a gun → the forest → back to work.

## 3. Money
16 annas are one rupee. The purse starts with 8 annas and the rifle with 2 cartridges.

| Work | What to do | Pay |
|---|---|---|
| Guard a field | Stand by the reapers until the field is cut | 8 annas |
| The lost goat | Find a goat at the edge of the forest; it follows home | 6 annas |
| Carry the post | Take the bag from the headman to the runner on the Dhunaghat path, and come back | 5 annas |

| Store | Price |
|---|---|
| 2 rifle cartridges | 4 annas |
| 4 shotgun cartridges | 4 annas |
| Old double shotgun | 2 rupees |

Bait and machan join the store when they work in the forest (next spec).

## 4. Requirements

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-26.01 | "Free roaming" in the menu opens Pali with open doors. The gorge walk stays | Automatic run |
| R-26.02 | The headman offers the work above, one at a time. It can be repeated | Automatic run of each |
| R-26.03 | The store sells for annas and says when the purse is too small | Tests |
| R-26.04 | Work never pays for a killed animal. The tigress brings nothing | Test: no pay without finished work |
| R-26.05 | With no cartridges and no money there is always work | Test |
| R-26.06 | Shooting a village animal costs its price, down to an empty purse. Shooting a person closes the village for this day: no work, no store, doors barred | Tests, automatic run |
| R-26.07 | Purse, guns and cartridges are saved, apart from the missions | Test |
| R-26.08 | Kakar and ghooral live round the village | Automatic run |
| R-26.09 | No real money anywhere | Review |

## 5. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-31 | First version | See above |
