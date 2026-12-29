# Test Cases

**All cases below are `Not Run`: the 1907 game does not exist yet.** Results go into `TEST_EXECUTION_REPORT.md`. The prototype and 1974 cases are in `Archive_1974/`; the player and touch cases there (TC-02, TC-03) stay valid and are copied into the stage 1 spec.

Where: Auto, PC, Emu (emulator), Phone.

## Hunting and cartridges

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-20.01 | Auto | Hit head, then upper neck | Dies at once |
| TC-20.02 | Auto | Hit heart-lung area from the side | Runs, then dies |
| TC-20.03 | Auto | Hit body, leg, tail 100 times each | Never dies from that shot; wounded, leaves blood |
| TC-20.04 | PC | Follow a wounded animal | Trail can be followed to the end |
| TC-20.05 | Auto | Fire with 0 cartridges | Click; no shot; count stays 0 |
| TC-20.06 | Auto | Use cartridges, save, reload, repeat 10 times | Count never rises |
| TC-20.07 | Auto | Tap Fire and Load together | One action only |
| TC-20.08 | PC | Reach 0 cartridges and 0 credit in free roaming | Work is still offered; player can recover |
| TC-20.09 | Auto | Complete M11 | No credit given |
| TC-20.10 | Auto | Order goods, then save, close, load | Order and day kept |

## Heartbeat

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-21.01 | Auto | Raise fear from 0 to 1 | 65 to 150 beats, no jumps |
| TC-21.02 | Auto | Stand still after a scare | Falls back within the set time |
| TC-21.03 | Phone | Switch off sound, vibration, pulse one by one | Only that one stops |
| TC-21.04 | Phone | Aim calm and afraid | Clear difference; still possible to hit |

## Climbing and machan

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-22.01 | PC | Climb every marked tree | Up and down without sticking |
| TC-22.02 | PC | Build without enough material | Refused with reason; nothing lost |
| TC-22.03 | Emu | Press Home while building | Continues or cancels cleanly |
| TC-22.04 | PC | Wait on the machan upwind, then downwind | Animal scents the player only upwind |

## Tracking and animals

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-23.01 | PC | Follow each M10 sign in both directions | Direction of print is always true |
| TC-23.02 | Player | Stranger follows the trail | Succeeds without help |
| TC-23.03 | Auto | Approach from upwind, downwind, running, still | Awareness as designed |
| TC-23.04 | PC | Hear an alarm call | A true cause exists |
| TC-23.05 | Auto | Look for a tigress outside her missions | None exists |

## Story and history

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-24.01 | PC | Compare every event E01–E47 with the finished scenes | All present, in order |
| TC-24.02 | PC | M11: fire perfectly with cartridge 1 and 2 | History is unchanged |
| TC-24.03 | PC | M11: miss with cartridge 3 | Fade and retry with three cartridges |
| TC-24.04 | PC | Search all scenes for objects made after 1907 | None |
| TC-24.05 | PC | Rifle in each mission against `HISTORICAL_EQUIPMENT.md` | .500 for the hunt; .275 only in M13 |
| TC-24.06 | Reader | Kumaoni reader reviews dialogue and dress | Accepted |
| TC-24.07 | PC | Compare text with the chapter | No copied sentences |

## World, phone and interruptions

| ID | Where | Steps | Expected |
|---|---|---|---|
| TC-25.01 | Phone | Cross 10 square borders running | No pause over 50 ms, no holes |
| TC-25.02 | PC | Push against every map edge | Cannot leave |
| TC-25.03 | Phone | Standard 5-minute walk | 30 FPS, memory within target |
| TC-25.04 | Phone | 30 minutes | FPS within 10% of start |
| TC-25.05 | Emu | Home, lock and return during M11 | Pause; no unfair death |
| TC-25.06 | Auto | Cut the save file in half | Backup loads, message shown |
| TC-25.07 | Emu | Start in flight mode | Fully playable |
| TC-25.08 | Emu | All screen sizes in the UI document | Nothing cut off |
