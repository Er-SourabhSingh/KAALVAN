# SPEC-20: Stage 1, the proof

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| Approved | 1 | D-15 to D-24 | Owner approved stages 0 to 2 and told us to start, 2026-12-29. The owner has not yet read this detailed spec |

## 1. Goal
One corner of the gorge (square G3) at final quality, with one person, one barking deer, sound and heartbeat. It answers: *can we make this look and feel real, and does it run on weak phones?* In parallel, a grey tigress shows whether our own animation is good enough.

## 2. Scope
**In:** 100 × 100 m playable ground inside a 500 × 500 m real-height square, plants and rock, afternoon light, Corbett walking, running and crouching, barking deer, heartbeat, three quality levels, grey tigress walk.
**Not in:** weapons, missions, saving, villages, climbing, the finished tigress.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-20.01 | Ground uses the real heights of G3 | Must | At 20 test points, height is within 1 m of the source data |
| R-20.02 | Ground is a mesh with 3 detail levels | Must | No visible holes between levels |
| R-20.03 | Oak, fern, grass, rock and leaf litter at final quality | Must | Owner says the corner looks believable |
| R-20.04 | Low, Medium and High levels | Must | Changing level changes plants, distance, textures; game rules stay the same |
| R-20.05 | Corbett has a human body, period clothes and animation | Must | Feet slide less than 5 cm per step |
| R-20.06 | Barking deer grazes, notices, barks and flees | Must | Reacts to noise, sight and wind as in the AI document |
| R-20.07 | Heartbeat follows fear | Must | 65 to 150 beats; TC-21.01 to 21.03 pass |
| R-20.08 | Steps, forest sound, breath | Must | Every file has a licence row or is made by us |
| R-20.09 | 30 FPS on a 4 GB phone | Must | Standard 5-minute walk; Blocked until a phone is borrowed |
| R-20.10 | Grey tigress: skeleton, body shape and walk | Must | Correct cat footfall order; feet slide less than 3 cm; body under 12,000 triangles; owner judges the video |
| R-20.11 | Tigress face, stripes and fur | Must | Low draws painted skin only; Medium and High add 5 and 10 layers of hair; owner judges video and pictures |

## 4. Tigress starting values

| Value | Start | Reason |
|---|---|---|
| Length nose to rump / back height at shoulder | 1.77 m / 0.87 m (as built) | Within the general range for an adult tigress; to be checked against a reference |
| Walk | 0.85 m/s, one stride 1.2 s (tuned from 1.1 m/s, which overstretched the legs) | Lateral-sequence walk: left hind, left fore, right hind, right fore |
| Ground contact per foot | 64% of the stride | Slow walk of a heavy cat |

## 5. Design
Source models are made by scripts in `Game/ArtSource/`, so every change can be repeated. They export FBX into `Assets/_Project/Art/`. Architecture: `TECHNICAL_ARCHITECTURE.md`.

## 6. Order of work
Tigress grey walk → ground mesh → heartbeat rules and tests → plants → Corbett → deer → sound → quality levels → phone.

## 7. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First version | Stage approval |
| 2026-12-30 | R-20.05 built. Crouch added: 0.9 m/s, noise 3 m, camera 0.5 m lower. Body from MakeHuman approved by the owner | Owner's request |
| 2026-12-29 | R-20.11 added after the owner approved the grey walk and asked for face, stripes and fur | Owner's request |
| 2026-12-30 | R-20.01: a strip of 8 m on both sides of the stream may differ up to 4 m from the source. The 25 m data has false pits there, so its water would run uphill. Everywhere else 1 m stays | To be confirmed by the owner |
