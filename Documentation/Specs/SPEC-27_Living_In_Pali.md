# SPEC-27: Living in Pali: food, water, talk, map

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved to build | 4 | SPEC-25, SPEC-26 | Asked for by the owner on 2026-12-31 ("Corbett should be able to eat what he hunts; it should feel like a simulation of real life; people should talk; the map should show where things are"). He has not yet read this detailed spec |

## 1. Goal
Free roaming feels like a day of real life: a man gets hungry and thirsty, cooks what he has shot, and lives among people who talk to him and to each other.

**Fiction (F)**, with a true core: in the chapter Corbett shot three ghooral so that the people of Pali had meat (V).

## 2. Food and water (free roaming only)
The story missions have no hunger. They follow the book.

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-27.01 | Food and water go down with time; running costs more. Full food lasts about 25 minutes, full water about 15 | Tests |
| R-27.02 | A shot kakar or ghooral gives meat: 4 pieces, once. He kneels beside it. No cutting is shown (D-26) | Automatic run |
| R-27.03 | Raw meat is cooked on the fire in the yard, then eaten. Raw meat is never eaten | Tests, automatic run |
| R-27.04 | He drinks at the spring and at any stream | Automatic run |
| R-27.05 | The store sells bread and raw sugar for 1 anna | Test |
| R-27.06 | He can give meat to the village. It brings thanks and a meal, never money (keeps R-26.04) | Test, automatic run |
| R-27.07 | Low food or water: he cannot run for long and his hands are less steady. At zero he faints and wakes by the fire, fed by the village. He does not die of hunger | Tests, automatic run |
| R-27.08 | Two small bars show food and water. They warn when low | Pictures |
| R-27.09 | Food, water and meat are saved | Test |
| R-27.10 | Village animals give no meat to the player. They belong to a family | Test |

| Thing | Food | Water |
|---|---|---|
| Roasted meat, 1 piece | +35 | -4 |
| Bread and raw sugar | +25 | -2 |
| Drinking | 0 | to 100 |
| Meal from the village | to at least 60 | to at least 60 |

## 3. Talk

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-27.20 | The player can talk to every grown-up in the village who is outside. Each has lines of his own that fit his work and the fear in the village | Test: lines for every duty at high and low fear; automatic run |
| R-27.21 | People who stand near each other talk among themselves. The words are read when he is close | Automatic run |
| R-27.22 | They turn to each other and move their hands while they speak | Pictures |
| R-27.23 | They answer to what happened: a shot, a dead animal, meat he shared, a hungry Corbett | Test |
| R-27.24 | Text only. Voices wait for speakers of Kumaoni (D-25) | n/a |

All lines are invented (F) and need the Kumaoni reader's review.

## 4. Map

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-27.30 | The large map shows pictures for headman, store, fire, spring, and in free roaming the runner and the feeding places of wild animals | Picture |
| R-27.31 | The small map shows the same pictures when they are near | Picture |
| R-27.32 | The headman and the storeman are shown where they stand now | Automatic run |
| R-27.33 | Wild animals themselves are not shown. Only the places where they often feed | Review |

## 5. Not in this spec
Sleep, night and weather (they need the night lighting of M02), wild fruit, clothes and cold, illness.

## 6. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-31 | First version | See above |
