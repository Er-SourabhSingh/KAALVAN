# SPEC-02: Player Foundation

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| In Review | M2 | SPEC-01 `Verified` | n/a |

## 1. Goal
A character that moves reliably and is pleasant to control. Everything in the game is built on this.

## 2. Scope
**In:** walk, jog, run, jump, slopes, steps, third-person camera, placeholder character, test course. Keyboard and mouse input in the Editor.
**Not in:** touch (M3), stamina (M7), crouch and aiming (M6 and M8), climbing, final character art.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-02.01 | Movement logic never reads a device directly | Must | A test moves the player by sending intentions, with no keyboard or touch |
| R-02.02 | The player walks, jogs and runs relative to the camera | Must | **Given** flat ground, **when** each speed is held for 5 s, **then** measured speed is within 5% of section 4, also diagonally |
| R-02.03 | Starting, stopping and turning are smooth | Must | Run speed is reached within 0.4 s and stopping takes at most 0.3 s; no sideways jumps |
| R-02.04 | The player can jump | Must | **Given** ground contact, **when** jump is pressed, **then** the peak is 1.0 m ± 0.1; pressing again in the air does nothing |
| R-02.05 | Jumping is forgiving | Should | A jump works up to 0.1 s after leaving an edge, and when pressed up to 0.1 s before landing |
| R-02.06 | Slopes and steps behave correctly | Must | Slopes ≤ 45° and steps ≤ 0.35 m are walked smoothly; steeper slopes cannot be climbed, even by jumping |
| R-02.07 | The player never passes through or sticks in objects | Must | Running at every course wall from 8 directions for 5 s each shows no passing or sticking |
| R-02.08 | The camera follows from behind | Must | No visible shaking at 30 and 60 FPS |
| R-02.09 | The camera rotates | Must | Full horizontal turn; vertical from −35° to +60° |
| R-02.10 | The camera avoids walls and ground | Must | **When** backing into a wall or slope, **then** the camera never shows the inside of an object |
| R-02.11 | Animation matches movement | Must | Idle, walk, jog, run, jump, fall and land play correctly; no obvious foot sliding at normal speeds |
| R-02.12 | Falling out of the world is recovered | Must | **When** the player is 30 m below the lowest ground, **then** they return to the last safe place within 1 s |

## 4. Starting values

| Value | Start |
|---|---|
| Walk / jog / run | 1.8 / 3.5 / 5.5 m/s |
| Turn speed | 540° per second |
| Gravity | −20 m/s² (feels better than −9.81 in games) |
| Jump height | 1.0 m |
| Capsule | 1.75 m high, 0.3 m radius |
| Camera distance / height | 3.5 m / 1.5 m |
| FOV | 60 |

**Test course:** flat 50 m track with distance marks; ramps of 15, 30, 45 and 50°; steps of 0.2, 0.35 and 0.5 m; jump gaps of 1, 2 and 3 m; narrow passage 0.8 m; low ceiling; inside corners; a hole out of the world.

## 5. Design
Components from architecture §5 and §6. M2 needs only `PlayerInputReader`, `PlayerMotor`, `PlayerStateMachine` (Grounded, Airborne), `PlayerAnimator` and the data asset `PlayerMovementConfig`.

## 6. Edge cases

| Case | Expected |
|---|---|
| Jump under a low ceiling | Upward speed ends; no sticking |
| Walking off an edge | Falls naturally, no sudden drop |
| FPS falls to 15 | Same speed and jump height |
| Input released in the air | Limited air control continues |
| App pauses during a jump | Continues correctly |

## 7. Performance
Player and camera together: under 1 ms CPU on the test phone, no garbage per frame.

## 8. Owner steps in Unity
Written when approved.

## 9. Open questions
None blocking. Fall damage is assumed to start in M7.

## 10. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First version | No |
