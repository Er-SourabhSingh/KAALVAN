# SPEC-04: Forest Environment

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M4 | SPEC-03 `Verified`, licensed assets | n/a |

## 1. Goal
Tile C2 (500 × 500 m) feels like a real winter forest and runs at 30 FPS on the baseline phone.

## 2. Scope
**In:** 50 m beauty corner first (gate G2), then terrain, trees, grass, rocks, river, light, fog, sound, day/night, simple ranger post.
**Not in:** weather (M8), village, tile streaming, animals.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-04.01 | The beauty corner proves look and speed | Must | Holds ≤ 33 ms on Low; owner accepts the look on the phone. Otherwise stop at G2 |
| R-04.02 | Terrain follows the C2 plan | Must | Ranger post, meadow edge, river and two forest densities are recognisable |
| R-04.03 | All main paths are walkable | Must | A walk of every path finds no stuck places or holes |
| R-04.04 | Trees use LOD and collision | Must | No obvious popping at walking speed; trunks block the player |
| R-04.05 | Grass is dense near the player and fades out | Must | Fade distance follows the quality level |
| R-04.06 | The river can be waded at the ford only | Must | Walking speed is 60% in shallow water; deep water cannot be entered |
| R-04.07 | One game day lasts 48 minutes | Must | Sun, moon, fog and sky change smoothly with `GameClock` |
| R-04.08 | Night is readable | Must | The path is visible on the phone at 50% brightness in a lit room |
| R-04.09 | Sound matches the place | Must | Water grows near the river; birds by day, insects at night; no hard cuts |
| R-04.10 | Footsteps match the ground | Should | Earth, grass, stone and water sound different |
| R-04.11 | World borders feel natural | Must | The player cannot leave C2; a visible reason exists |
| R-04.12 | Performance is stable | Must | 30-minute walk on Low meets architecture §18 |

## 4. Starting values
Tree density: 250 per hectare in dense forest, 80 in open forest. Fog visibility: 60 m at dawn, 250 m at noon. Final density is set by G2.

## 5. Design notes
`GameClock`, `DayNightCycle`, `AmbienceController`, `SurfaceDetector`. Compare Forward with Forward+ and GPU Resident Drawer, and record numbers before choosing.

## 6. Edge cases
Time changes during pause (must not) · player jumps into deep water · quality changed during play · camera inside leaves.

## 7. Open questions
Tree sources · phone results · custom or free water shader.

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
