# SPEC-08: Story, Dialogue and Saving (First Playable)

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M8 | SPEC-07 `Verified`, approved Chapter 1 text | n/a |

## 1. Goal
Chapter 1 can be played from start to end, saved and loaded. This is the go/no-go point for the whole project (gate G4).

## 2. Scope
**In:** missions 1.1–1.3, dialogue, choices, trust, forest health, basic Evidence Board, save/load, tiles C3, B2, B3 with streaming, simple rain, rifle for a warning shot, main menu.
**Not in:** Chapters 2–6, darts, killing animals, side stories.

M8 is large, so it is delivered in four parts, each tested separately: **8a** save/load · **8b** missions and dialogue · **8c** village and streaming · **8d** Chapter 1 content.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-08.01 | Missions follow Locked → Available → Active → Completed or Failed | Must | No other change of state is possible (unit test) |
| R-08.02 | A mission cannot start without its prerequisites | Must | Entering the 1.2 area before 1.1 is done starts nothing |
| R-08.03 | Objectives accept actions done early | Must | A clue found before its objective is active still counts |
| R-08.04 | Dialogue supports choices, conditions and effects | Must | Chosen effects are visible in `StoryState` |
| R-08.05 | Dialogue is readable | Must | ≤ 90 characters per line, tap to finish, log available |
| R-08.06 | Choices have consequences | Must | Both choices of 1.2 and all three of 1.3 change later lines or values |
| R-08.07 | Evidence is collected and linked | Must | Supported and unsupported links are handled as in STORY §7 |
| R-08.08 | Save and load restore everything | Must | Position, time, needs, bag, missions, choices and evidence are equal before and after |
| R-08.09 | Interrupted saving never destroys a save | Must | **When** the app is killed during saving, 20 times, **then** a valid save always loads |
| R-08.10 | Damaged saves are handled | Must | The backup loads, with a message; no crash |
| R-08.11 | Old saves are upgraded | Must | A saved file from every earlier version loads |
| R-08.12 | Autosave at checkpoints and when leaving the app | Must | After force stop, ≤ 5 minutes are lost |
| R-08.13 | Tiles load without noticeable stops | Must | Crossing borders: no frame > 100 ms; no falling through |
| R-08.14 | Rain removes prints faster | Should | Prints on earth disappear in 1 game hour of rain |
| R-08.15 | The story never gets stuck | Must | Every fail and leave situation in 1.1–1.3 can still be completed |
| R-08.16 | Chapter 1 length | Should | New players need 45–75 minutes |

## 4. Design notes
Architecture §4, §9 and §11. Text IDs follow STORY §10.

## 5. Edge cases
Quit during dialogue · save in the air or during an attack · full storage · two missions use one clue · NPC frightened by gunfire · phone clock changed.

## 6. Open questions
Does the player own the rifle in Chapter 1, or borrow it from Daju? (Proposal: borrow, with 2 cartridges.)

## 7. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
