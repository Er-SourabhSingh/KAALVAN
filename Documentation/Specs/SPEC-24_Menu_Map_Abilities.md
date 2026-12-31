# SPEC-24: Menu, saving, map, and what Jim Corbett can do

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved to build | 4 | SPEC-20, SPEC-22, SPEC-23 | Asked for by the owner on 2026-12-31 (his message lists sections 2 to 6). He has not yet read this detailed spec |

## 1. Goal
The game behaves like a finished game: it starts in a menu, remembers where the player stopped, shows the way on a map, and lets Jim Corbett do what a hunter can do. Nothing solid can be walked through, and nobody can leave the built land.

## 2. Menu, saving, settings

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-24.01 | The game always opens the menu first: Continue, New game, Free walk, Settings, How to play, About | Continue is there only when something is saved |
| R-24.02 | New game opens a list of all 14 missions. Built ones can be started; the others say "not built yet" | Test: the list follows `MISSION_DESIGN.md` |
| R-24.03 | The game saves by itself at every step of a mission, and when the player leaves or the phone puts the game away | Test: a step saved in the village comes back with fields, fear and place |
| R-24.04 | Continue goes back to that step | Automatic run |
| R-24.05 | Settings: quality, look speed, sound, test numbers. Also from the pause menu | Values are kept after a restart; test |
| R-24.06 | A damaged save file never stops the game | Test |

## 3. Buttons and icon

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-24.10 | Buttons show pictures: run, crouch, jump, climb, aim, fire, load, map, pause, talk, light, door | Own drawings; owner judges |
| R-24.11 | The app has its own icon and the name KAALVAN | Seen in the APK |

## 4. Map

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-24.20 | A small round map in the corner with the player's direction and the goal | The goal stays at the edge when it is far; test |
| R-24.21 | A tap opens the large map: slopes, height lines, water, paths, houses, fields, names, the goal, the player | Pictures; owner judges |
| R-24.22 | North is marked on both | Picture |

This replaces the older idea in `UI_UX_DESIGN.md` that the player sees their place only near a landmark. Drawn like a map of that time (F: Corbett had no such map).

## 5. Solid world

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-24.30 | The player cannot walk through trees, rocks, walls, houses, people or animals | Automatic run against each kind |
| R-24.31 | People and animals go round trees, each other and the player | Automatic run |
| R-24.32 | At the end of the built land the player is stopped, and told why | Automatic run on all four sides |

## 6. Abilities

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-24.40 | Jump by button; also over the low yard walls | Automatic run |
| R-24.41 | Climb oaks and pines: up, look round, down again. Hands and feet touch the trunk | Automatic run, pictures |
| R-24.42 | Go into a house when the people open; a barred door stays shut | Automatic run at fear 90 and 10 |
| R-24.43 | Aim from the tree | Automatic run |

## 7. Remaining gaps of the village
More faces and cattle. Children were tried and left out: the way we sew clothes does not work on small bodies, and half-dressed children must never be shown. Voices need volunteers with signed permission (R-21.11) and stay open.

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-31 | First version | See above |
