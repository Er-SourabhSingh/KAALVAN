# SPEC-21: Village people and the story's way of playing

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| In work under D-28 | Sample after stage 1; full content in stages 4 and 5 | SPEC-20 (T-2104, human body), D-27 | Not approved |

## 1. Goal
The owner asked (2026-12-30) for realistic villages with people in them, as the story tells it, and for the whole game to play that way. A village must *show* the fear the tigress has caused, and the player must be able to change it by what they do.

This document covers people and daily life. Missions stay in `MISSION_DESIGN.md`. Labels V/S/R/F are explained in `HISTORICAL_RESEARCH.md`.

## 2. Scope
**In:** village people, their looks, animation, daily work, fear, talking, and which people each mission needs.
**Not in:** changes to the story, new named people, romance, fighting people, shops in story missions.

## 3. What the player sees, by mission

| Mission | People | What they do | Source |
|---|---|---|---|
| M02 | About 50 in Pali, behind doors | No one outside. Smoke, low voices, a bar being lifted. After the player lights a fire, doors open one by one | CH1 E06 |
| M03 | Headman, about 20 women and girls | Witnesses show what happened. Reapers cut five fields, only while the player stands guard | E08, E09, E11 |
| M04 | Three guides | Lead, point, retell the hunt bigger each time | E12 |
| M05 | Two guides, the family | Go to the ravine; ask for anything that can be cremated | E13, E14 |
| M06, M13 | The silent woman, two children, husband | She does not speak; at the end she does | E15, E45 |
| M08 | 8 people growing to 30 | Walk close together on the road; travellers tell what they saw | E18 to E20 |
| M09 | Tahsildar, one man with a lantern | Visit, talk, walk home in the dark | E21, E24 |
| M10 | Messenger, the man and his wife, the companion | Bad news; the companion follows, frightened | E25 to E30 |
| M11, M12 | 298 beaters, the bereaved man, relatives | Noise from the ridge, anger, calm, torches | E32 to E42 |

## 4. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-21.01 | Every person has a real human shape, period clothes and animation | Must | No placeholder bodies in a finished mission; feet slide less than 5 cm per step |
| R-21.02 | People do not look like copies | Must | No two people within 10 m share the same head **and** outfit |
| R-21.03 | A village has a fear value from 0 (calm) to 100 (locked in) | Must | Same village at 90, 50 and 10 looks clearly different to a tester who is not told the value |
| R-21.04 | Fear changes what people do | Must | The table in section 5 is followed in an automatic test |
| R-21.05 | Fear moves only through story events and the player's protection | Must | Walking about or waiting does not lower it |
| R-21.06 | People work: cut wheat, carry water, grind, tend cattle, sit by a fire | Must | Each work has a start, a loop and an end; tools are in the hand |
| R-21.07 | People notice the player | Must | Within 6 m they look; within 3 m they can be spoken to |
| R-21.08 | People react to a growl, a shot or an alarm call | Must | They stop, gather and go indoors; nobody walks through a wall or door |
| R-21.09 | The player cannot hurt people | Must | The rifle lowers when a person is in the line of fire |
| R-21.10 | Victims and mourners are treated with respect | Must | No body in detail; a Kumaoni reader has checked the scene |
| R-21.11 | Voices in Hindi or Kumaoni by volunteers, with subtitles | Should | Signed permission for each voice; no invented language |
| R-21.12 | 30 FPS on a 4 GB phone with a village in view | Must | Measured on a real phone |

## 5. Fear and behaviour (starting values)

| Fear | Doors | Outside | Fields | Talk |
|---|---|---|---|---|
| 70 to 100 | Barred | Nobody; faces at a crack | Empty, wheat uncut | Through the door, short |
| 40 to 69 | Half open by day | Men in groups, women near the houses | Worked only while the player guards | Worried, wants to tell |
| 0 to 39 | Open by day | Children, water, cattle, grinding | Worked in groups | Free, invites the player to the fire |

After dark everyone is indoors at every value until the tigress is dead. The torches of M12 are the first night outside; that contrast is the reward.

## 6. Design
- **Bodies:** the skeleton made for Corbett (T-2104) is shared by all adults, so each animation is made once. One male and one female body, 5 heads, 4 outfits, height scaling; a child body for M06. Named people get their own face.
- **Clothes and houses:** as in `CHARACTER_DESIGN.md` section 3 and `HISTORICAL_RESEARCH.md` section 4.
- **Behaviour:** each person has a list of places and work. The village sends them according to fear and hour. Hand-written states, as for animals (D-11).
- **Not shown as good:** separate quarters and springs by caste existed. The game may show this briefly, never as normal.

### 6.1 First people (built for the last hunt)
Six bodies: Tahsildar, three village men (Ganga, Mohan, Bir), two women (Basanti, Hira). The names are only labels in the project; the game does not show them as historical people. Movements: stand, walk, run, talk, greet, shout, drum, squat, reap. Each person has a full body of at most 9,000 triangles and a light one of about 2,600.

In the last hunt: the Tahsildar holds the shotgun and gives it away; 22 beaters stand on the skyline (9 on Low); at the end five men come down.

## 7. Performance

| Level | Full people near | Simple people | Beyond |
|---|---|---|---|
| Low | 8 | 12 | Flat figures |
| Medium | 15 | 20 | Flat figures |
| High | 25 | 30 | Flat figures |

Main people 10,000 triangles, others 1,500 to 4,000. These are targets, not measurements. Mission-critical people are never removed on Low.

## 8. Order of work
1. **Village sample** (proposed right after stage 1): one stone house and yard, one field edge, three people (reaper, woman with water, old man by the fire), fear at 90, 50 and 10.
2. Owner judges; then phone test.
3. Pali people for M02 to M07, then Champawat and the crowd.

Guess for step 1: 60 hours, not measured. It brings part of stage 4 forward; it is not extra content.

## 9. Open questions

| ID | Question | Proposal |
|---|---|---|
| Q-21.1 | Build the sample right after stage 1, before the last stand (stage 2)? | Yes: people are the largest unknown after the tigress |
| Q-21.2 | How do we make human bodies for free? | Start from a free MakeHuman body and make clothes ourselves. Licence is checked before download |
| Q-21.3 | Who speaks and who reviews Kumaoni? | Owner finds volunteers (T-2011) |

## 10. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-30 | First draft after the owner's request | No |
| 2026-12-30 | Section 6.1. The last hunt (stage 2) was built before the village sample, against Q-21.1 | D-28: owner wants the whole checklist done |
