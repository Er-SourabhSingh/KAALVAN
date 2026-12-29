# Story Design: The Man-Eater Mystery

Contains full spoilers. All people, places and events are fictional. Historical accounts such as Jim Corbett's inspire the mood and field craft only; no text, plot or character is copied, and Corbett never appears as a character.

## 1. Premise

Winter, 1974. In four months, seven people have died in Kaalvan Valley. The villagers of Banjkhet blame a tigress they call **Kaali Rekha**, "the Black Line", for the dark stripe across her shoulder. Some say she is not an animal at all.

The law has changed. A tiger can no longer be shot because people are afraid; the Forest Department must prove that this animal is the killer. The player has until the pass opens in spring, when hired guns arrive and will shoot every tiger they see.

**The truth:** Kaali Rekha did kill, but only after a steel trap crippled her front paw. Three of the seven deaths were not hers. A timber smuggling ring killed or left people to die, then used the legend to keep villagers out of the eastern forest.

**Theme:** fear looks for a monster. Evidence finds a cause.

## 2. Main characters

The player is Arjun or Meera first; Kabir and Tara come later (GDD §5). The plot is the same. Some lines change with background.

| Character | Role | Wants | Hides |
|---|---|---|---|
| **Ranger Savitri Joshi** | Forest range officer, mission giver | To prove the new law can work | She ignored an early report about traps |
| **Pradhan Mohan Singh Bora** | Village head | To keep the village from leaving | He accepted money from the timber contractor |
| **Bhuvan "Daju" Rawat** | Retired shikari, mentor | To avoid one more killing | He wounded a tiger years ago and never followed it |
| **Devendra Sah** | Timber contractor, human antagonist | The eastern forest | He sets the traps and stages evidence |
| **Kaali Rekha** | Tigress, about 9 years old | To feed two cubs with a ruined paw | n/a |

## 3. Supporting NPCs

| NPC | Function |
|---|---|
| Kamla Devi | Healer; medical supplies; first to doubt the legend |
| Gopal | Boy, 11; saw something at the river; rescue mission |
| Nandan | Sah's young worker; possible witness |
| Lachhi | Herder; livestock protection missions |
| Constable Pant | Police contact; needs real evidence |

## 4. The central threat

The tigress is dangerous, clever and sympathetic. She never attacks without warning signs: silence, alarm calls, fresh tracks. Her left front paw leaves a **twisted, shallow print**. That print is the most important clue in the game: attack sites without it were not hers.

## 5. Chapters

Tile codes refer to `WORLD_DESIGN.md`. Chapter 1 is the first playable story (M8).

| Ch. | Title | Missions | Turning point |
|---|---|---|---|
| 1 | **Pugmarks** | 1.1 Arrival · 1.2 The Water Path · 1.3 First Night | The print is of a wounded animal |
| 2 | **The Night Vigil** | 2.1 Lachhi's Herd · 2.2 The Machan · 2.3 Blood on Oak | She takes a goat and ignores an easy human target |
| 3 | **Two Trails** | 3.1 Old Graves · 3.2 Gopal Is Missing · 3.3 Boot and Paw | Boot prints; some deaths happened elsewhere |
| 4 | **Iron Jaws** | 4.1 Snare Line · 4.2 The Depot · 4.3 Nandan's Word | Sah's traps are found; he knows |
| 5 | **The Ravine Mother** | 5.1 Drag Marks · 5.2 Small Prints · 5.3 Storm | She has cubs |
| 6 | **The Reckoning** | 6.1 The Pass Opens · 6.2 The Cave · 6.3 What Remains | Final choice |

### Chapter 1 in detail

**1.1 Arrival** (C2)
- *Objectives:* walk to the ranger post; talk to Savitri; collect the kit; meet Daju and learn to read a track.
- *Teaches:* movement, camera, interaction, Focus mode.
- *Done when:* the training trail is followed to a chital herd without scaring it. If they flee, Daju comments and the mission continues.

**1.2 The Water Path** (C2 → C3)
- *Needs:* 1.1.
- *Objectives:* reach the river path where the seventh victim was found; find 4 of 6 clues; make a plaster cast of the twisted print; report to Savitri.
- *Choice:* tell the villagers the truth ("she is wounded") or say nothing yet.
- *Fail:* leaving the area pauses the mission; clues are never lost.

**1.3 First Night** (C3)
- *Needs:* 1.2.
- *Objectives:* prepare fires; guard the edge of the village until dawn; follow the sounds; see her for the first time.
- *Choice:* fire a warning shot, use fire, or stay still and watch.
- *Consequence:* see table below. She cannot be killed here; she stays behind cover and leaves. The player is told only that the shot is not clear.

## 6. Choices and consequences

| Choice | When | Effect |
|---|---|---|
| Tell or hide the truth | 1.2 | Tell: Trust −5 now, +15 in Ch. 3. Hide: Trust +5 now, −10 when found out |
| Warning shot / fire / watch | 1.3 | Shot: she becomes wary, later sightings are harder. Fire: neutral, uses supplies. Watch: gives the evidence "She limps" |
| Allow revenge on another tiger | 2.3 | Allow: Trust +10, Forest Health −20, later proof it was innocent. Stop: the reverse |
| Accuse the Pradhan publicly | 3.3 | Loses his help or, with proof, turns the village |
| Free the snared leopard | 4.1 | Risk of injury; Forest Health +15 |
| Protect or pressure Nandan | 4.3 | Decides whether a witness exists |
| Tell anyone about the cubs | 5.2 | Changes who arrives at the cave |

Effects are stored as story flags. The numbers are tuning values.

## 7. Evidence Board

Twelve key pieces of evidence, for example: twisted print, trap parts, boot cast, cut rope, timber ledger, Gopal's story, limp sighting.

| Theory | Truth | Needs |
|---|---|---|
| The killer is wounded | True | Twisted print + limp sighting or blood |
| She killed all seven | False | n/a |
| Some deaths were staged | True | Boot cast + body position + cut rope |
| Sah controls the traps | True | Trap parts + ledger or Nandan |

"**Case proven**" means the last two true theories are supported.

## 8. Endings

| Ending | Conditions | Result |
|---|---|---|
| **A. The Keeper** | Case proven, dart used successfully, Forest Health ≥ 60 | She is treated and moved with her cubs; Sah is arrested; Banjkhet becomes a watch village |
| **B. The Hard Mercy** | Case proven, she is shot | Her cubs are rescued; Sah is arrested; Daju finally speaks about his past |
| **C. The Legend** | Case not proven, she is shot | The village celebrates. A month later, an eighth person dies in the eastern forest |
| **D. The Shadow** | She escapes or is let go | Case proven: a fragile peace. Not proven: the hired guns enter the valley |

If the case is proven and a dart is used but Forest Health is below 60, she survives in captivity and the cubs are moved separately (Ending A, sadder version). No ending is labelled "good" or "bad". A shot is always possible and never celebrated.

## 9. Conservation and rescue

- Every chapter has at least one full non-lethal path.
- At least one rescue per chapter from Chapter 3.
- Killing is never required to finish the campaign.
- Field journal pages teach real wildlife facts, checked against reliable sources.

## 10. Dialogue requirements

- Lines of 90 characters or fewer; at most two lines on screen.
- About 60–90 lines per chapter; Chapter 1 must stay under 90.
- Short, plain sentences, with light use of local words explained by context.
- Each line has an ID (`dlg.1.2.savitri.03`), speaker, text key and optional condition. Text lives in a table, not in code.
- No voice acting (A-05).

## 11. Sensitivity rules

- Villagers are clever people under pressure, not superstitious props.
- Beliefs are treated with respect; the game neither mocks nor confirms them.
- Deaths are never shown. Aftermath is shown by objects: a dropped pot, a shawl.
- Children are never harmed on screen; Gopal always survives.
- A reader familiar with Kumaon should review names, dress and dialogue before release.
