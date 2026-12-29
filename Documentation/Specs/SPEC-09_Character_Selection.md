# SPEC-09: Character Selection

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M9 | Gate G4 passed | n/a |

## 1. Goal
The player chooses who they are, and the game remembers.

## 2. Scope
**In:** Arjun, Meera, preview, colour and clothing options, bonuses, different dialogue lines, button layout editor.
**Not in:** Kabir, Tara, paid cosmetics, face editing.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-09.01 | Two complete characters | Must | Both finish Chapter 1 with correct animations |
| R-09.02 | 3D preview can be turned | Must | ≥ 30 FPS on the baseline phone |
| R-09.03 | Customisation of outfit, head, pack, hair and skin | Must | ≥ 3 choices each; preview updates within 0.5 s |
| R-09.04 | Cancel changes nothing | Must | Back returns the earlier look |
| R-09.05 | Choice is part of the save | Must | Different save slots keep different characters |
| R-09.06 | Bonuses match GDD §5 | Must | Unit test for each bonus |
| R-09.07 | Bonus is explained before choosing | Must | Shown in plain text |
| R-09.08 | Story reacts to the character | Should | ≥ 5 different lines in Chapter 1 |
| R-09.09 | Unknown or removed option in a save | Must | Default is used; no crash |
| R-09.10 | New character costs no new code | Must | A test character is added using data only |
| R-09.11 | HUD layout editor | Should | Move, resize, opacity, reset; saved; cannot leave the screen |

## 4. Design notes
`CharacterDefinition` data asset. All use one Humanoid rig. Colours use shared materials with property changes, to avoid extra draw calls; verify with the SRP Batcher.

## 5. Edge cases
Fast switching · low memory in preview · choice with no save slot free.

## 6. Open questions
Can the character be changed during a story? (Proposal: no.)

## 7. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
