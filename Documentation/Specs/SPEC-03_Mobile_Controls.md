# SPEC-03: Mobile Controls

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| In Review | M3 | SPEC-02 `Verified`, T-0012 wireframe | n/a |

## 1. Goal
Play comfortably with two thumbs on any supported phone.

## 2. Scope
**In:** joystick, touch camera, Run and Jump buttons, interaction, pause, Back button, safe area, sensitivity.
**Not in:** health display (M7), aiming and fire (M8), layout editor (M9), final art.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-03.01 | The HUD stays in the safe area | Must | On all 5 sizes in UI §6 nothing is cut off or under a camera hole |
| R-03.02 | Touch targets are large enough | Must | Every target ≥ 48 dp with gaps ≥ 8 dp |
| R-03.03 | The joystick appears under the thumb | Must | **When** a finger lands in the left 40%, **then** the joystick appears there and follows it until release |
| R-03.04 | Push distance controls speed | Must | Under 12% no movement; 12–60% walk; above that jog; RUN makes it run |
| R-03.05 | Dragging on the right turns the camera | Must | The same physical drag turns by the same angle (± 5%) on two resolutions |
| R-03.06 | Several fingers work together | Must | Move + look + jump at once for 60 s shows no stuck or swapped input |
| R-03.07 | Buttons react immediately | Must | Visual reaction in the next frame; the action happens once per tap |
| R-03.08 | One interaction button shows the best target | Must | **Given** two objects within 2.5 m, **then** the one closest to the view centre is chosen, and the verb is shown |
| R-03.09 | Interactions cannot be doubled | Must | 10 fast taps on a one-time object trigger it once |
| R-03.10 | Pause freezes the game | Must | Movement, physics and time stop; Resume continues exactly |
| R-03.11 | Back button works | Must | In game: opens pause. In pause: resumes. Never closes the app without a question |
| R-03.12 | Interruptions are handled | Must | **When** the app returns from the background, **then** pause is shown and no input is stuck |
| R-03.13 | Camera sensitivity is adjustable and remembered | Should | The value is the same after restarting the app |

## 4. Starting values
Joystick 120 dp, dead zone 12%. Buttons 64–80 dp. Camera 0.25° per dp at sensitivity 1.0. Interaction range 2.5 m.

## 5. Design
- `TouchJoystick` and `TouchLook` feed the **same** `PlayerInputReader` as the keyboard. `PlayerMotor` does not change; if it must, SPEC-02's design was wrong.
- `IInteractable`: `Verb`, `CanInteract`, `Interact`. Used later by NPCs, signs, items and camps.
- `ScreenManager` handles the pause screen and Back.

## 6. Edge cases

| Case | Expected |
|---|---|
| Finger slides from joystick to the right half | Still controls the joystick |
| Finger starts on a button and drags | Camera does not move |
| Phone turned 180° | HUD follows the safe area |
| Object disappears while the button is shown | Button hides, no error |
| Pause while the joystick is held | Movement is zero after Resume until touched again |

## 7. Performance
HUD under 1 ms CPU and 15 batches on the phone. No garbage while dragging.

## 8. Owner steps in Unity
Written when approved.

## 9. Open questions
Hindi rendering result (T-0308) decides whether D-06 stays.

## 10. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First version | No |
