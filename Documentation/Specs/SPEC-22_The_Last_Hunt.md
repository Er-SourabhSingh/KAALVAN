# SPEC-22: The last hunt (mission M11), first playable game

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved to build | 2 | SPEC-20, D-18, D-28 | Stage 2 approved 2026-12-29. On 2026-12-30 the owner told us to start all listed work towards the final game (D-28). The owner has not yet read this detailed spec |

## 1. Goal
A complete small game: menu, one mission with a beginning, tension and an end, and the way back to the menu. It plays the last hunt of the chapter (E32 to E37).

## 2. Scope
**In:** menu, valley floor with a real stream, forest sounds, rifle with three cartridges, aiming, hit rules, heartbeat and breath, tigress that runs, stops, threatens, climbs and falls, shotgun, ending, retry.
**Not in:** the beaters as visible people, the Tahsildar's body (SPEC-21), voices, saving, other missions, torches (M12).

## 3. Course of the hunt

| Step | What happens | The player | Fails when |
|---|---|---|---|
| 1 Too early | Drums and shouts start too soon | Runs down to the short grass by the stream | n/a |
| 2 Cover | Waiting | Crouches in the grass and stays still | n/a |
| 3 Turned back | She comes down the far slope; the Tahsildar's shots turn her | May fire: very far, almost no chance | n/a |
| 4 She stops | She breaks out nearer and stands | Fires. The rifle shoots high; a hit lands too far back | n/a |
| 5 She turns | She comes towards him | Needs a hit in the shoulder, heart or head | Bad hit, miss, or no cartridge: she charges |
| 6 Empty rifle | She growls and decides | Does not move | He moves: she charges |
| 7 The rock | She crosses the stream and climbs the rock | Runs for the shotgun, comes back | n/a |
| 8 The last shot | She lies on the ledge | Fires from close by | n/a |
| 9 Silence | The forest sounds come back slowly | Reads the ending | n/a |

A charge ends in a black screen without a picture of the attack. The player starts again at step 2 with three cartridges.

## 4. Requirements

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-22.01 | Menu with the hunt and a free walk | Both start and can be left again |
| R-22.02 | Exactly three cartridges; two in the rifle, one to load | A fourth shot is impossible; test |
| R-22.03 | Hit rules follow D-18 | Head, neck, heart area: deadly. Elsewhere: wound. Test with a real skeleton pose |
| R-22.04 | Sights move with the heart | Sway grows with beats per minute |
| R-22.05 | The steps of section 3 follow each other | Automatic test of the rules; one full run on the PC |
| R-22.06 | Ground sounds, stream, wind, cicadas; quiet when she is near | Each sound has a licence row |
| R-22.07 | The tigress runs, stands, snarls, climbs and falls with animation | No sliding pose; owner judges |
| R-22.08 | No blood spray, no attack picture | Checked in pictures |
| R-22.09 | 30 FPS on the test phones | Blocked until measured |

## 5. Differences from the chapter (label F)
- Distances are smaller: she appears at about 120 m, not 300 yards, because of the size of the valley floor.
- The Tahsildar stands near the player with his shotgun, not high on the hill.
- 22 beaters stand for the 298 (9 on Low). At the end five men come down, without the anger the chapter tells of.

## 6. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-30 | First version | See above |
| 2026-12-30 | People added (SPEC-21, section 6.1) | D-28 |
