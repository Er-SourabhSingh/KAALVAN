# SPEC-23: The village and the mission "Closed Doors" (M03 with the fire of M02)

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved to build | 4 (moved forward) | SPEC-20, SPEC-21, SPEC-22 | On 2026-12-31 the owner told us to start building the village. The owner has not yet read this detailed spec |

## 1. Goal
The first real village: stone houses, yards, terraced wheat fields and people whose doors and work show how afraid they are. The player changes that fear in one complete mission: light a fire, hear the people, guard the harvest of five fields.

Labels V/S/R/F are explained in `HISTORICAL_RESEARCH.md`.

## 2. Scope
**In:** place on the real land, two yards with eight houses, five wheat fields, spring, paths, doors that open with trust, 10 villagers with work, fear value, the mission, menu entry, automatic check.
**Not in (later):** the night by the road (E07), the failed rescue acted out (E09), searching for tracks (E10), cattle, children, voices, a baked night light, saving.

## 3. Place

- A gentle spur facing south, 1.4 km south-east of the gorge, on the measured land. Pali's true site is not known to us (`WORLD_DESIGN.md`), so the exact place and plan are **R**.
- Middle: x 500, z −1300. All village places are given as u (along the slope, to the east) and v (up the slope), in metres.

| Part | u | v | Level |
|---|---|---|---|
| Lower yard, five houses in one row | 6 to 50 | −5 to 13 | 95.2 |
| Upper yard, three houses | 12 to 42 | 27 to 43 | 101.2 |
| Five wheat fields, one under the other | 0 to 36 | −6 to −46 | each follows the slope |
| Fallow terraces | around | | follows the slope |
| Spring with a small stone house | −38 | 5 | ground |
| Path from the forest | −70 to 6 | about 0 | ground |

Houses (V, G1911): stone, slate roof, two storeys, in rows; cattle below, people above; paved yard with a low wall; straw kept in a tree.

## 4. The mission

| Step | What happens | The player | 
|---|---|---|
| 1 Arrival | Every door is shut. Nobody answers | Walks into the yard |
| 2 Fire | An empty hearth in the yard | Goes to it and lights it |
| 3 Doors | A bar is lifted. The headman comes first, then others, one by one | Stays near the fire |
| 4 Listening | The headman tells of five days inside. A woman tells what she saw | Talks to both |
| 5 Harvest | Six reapers cut five fields. They work only while he stands guard near them | Guards. If he goes away they run home |
| 6 Alarm | After the second field a barking deer calls below. All stop | Goes to the forest edge and looks |
| 7 Evening | Doors open, water is fetched, people sit by the fire | Goes back to the headman |
| 8 End | Words | Back to the menu |

A shot, for whatever reason, frightens everybody indoors.

## 5. Requirements

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-23.01 | Fields and yards lie level on the real slope; walls hold them | Test: level within 0.15 m across a field; no step in a path higher than 0.35 m |
| R-23.02 | Fear 0 to 100 decides doors, people outside and work, as in SPEC-21 section 5 | Test of the table at 90, 50 and 10 |
| R-23.03 | Fear changes only by the fire, listening, guarded harvest, alarm, shot | Test: waiting changes nothing |
| R-23.04 | Wheat is cut only while the player guards | Test of the rules; seen in the automatic run |
| R-23.05 | Nobody walks through a wall, a house or a closed door | Test: every way between two places stays inside the allowed areas |
| R-23.06 | People look at the player within 6 m and talk within 3 m | Automatic run |
| R-23.07 | The mission can be played from start to end | Automatic run on the PC with 0 errors |
| R-23.08 | Replaced by SPEC-25, R-25.20 (D-29). Before: the rifle goes down when a person is in its line | - |
| R-23.09 | The village at 90, 50 and 10 looks clearly different | Pictures; owner judges |
| R-23.10 | 30 FPS on the test phones | Blocked until measured |

## 6. Differences from the chapter (label F)
- The fire, the talk and the harvest happen in one day. In the chapter the night on the road (E07) lies between them.
- Six reapers stand for the whole village; a field takes about one minute.
- The alarm by the barking deer is ours. It uses what the chapter teaches about alarm calls.
- What people say is written by us, not quoted.

## 7. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-31 | First version | See above |
