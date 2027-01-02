# SPEC-28: The Whole Story in Simple Steps

**Status:** Built as a first form on 31 December 2026. The owner asked for the complete story on that day. Full-quality versions follow one by one.

## Why
Only two of the fourteen missions (M03 and M11) had their own gameplay. The owner wants to play the story from start to end now. So the other twelve missions are told with a small set of steps that already work: walk, look, talk, wait, shoot.

## Requirements

| ID | Requirement |
|---|---|
| R-28.01 | Every mission M00 to M13 can be started from the menu |
| R-28.02 | A finished mission leads straight to the next one. After M13 the menu opens |
| R-28.03 | A told mission is a list of steps: **Go** (walk to a place), **Look** (find a sign), **Talk** (listen to a person), **Stay** (wait at a place while afraid), **Shoot** (three ghooral), **Card** (words on a dark screen) |
| R-28.04 | Each step has a task on the screen, a mark in the world and on the map |
| R-28.05 | The game is saved after every step and goes on from there |
| R-28.06 | Shooting a person ends the mission. It goes on from the last saved step (as in D-29) |
| R-28.07 | M02 plays by moonlight. Leaving the tree starts the wait again |
| R-28.08 | M04 needs three dead ghooral. When the cartridges run out, the guide gives four more. **Replaced by SPEC-29 (R-29.07)** |
| R-28.09 | In M10 running at the pool starts the wait again. The tigress is heard, not seen |
| R-28.10 | No body of a victim is shown. Beads, cloth and words carry the scene |
| R-28.11 | All words are our own. The events follow the chapter |

## Where each mission is played

| Mission | Place used now | What is still missing for the full version |
|---|---|---|
| M00 A Promise | Forest path | Camp in Malani, office in Naini Tal |
| M01 Four Marches | Forest path, three men | Dhari, Mornaula, Devidhura; six men |
| M02 The Road by Moonlight | Pali | Moon, better night light, sitting pose, night sounds |
| M04 Meat and Trust | Grass east of Pali | Pine, old Martini-Henry, long shot over the valley |
| M05 What the Ravine Says | Oaks below Pali | Visible signs: pug marks, drag mark, cloth |
| M06 The Woman Who Lost Her Voice | Upper houses | Her own model and movements |
| M07 Three Days | Round Pali | Day and evening light, lookout tree |
| M08 Twenty Men | Forest path, five men | Long road, thirty people, drawn pictures for the tale |
| M09 The Wrong Tracks | Forest path | Bungalow, calf, leopard tracks, lantern at dusk |
| M10 Blue Beads | Forest path | Visible trail, pool, falling earth, 30-foot rock |
| M12 Torches | Ground of the last hunt | Crowd, torches at night, carrying her up the hill |
| M13 The Voice | Upper houses | The skin, her voice, the ending scene |

**Known gap:** the signs in "Look" steps are told in words. Nothing is modelled at the place yet.

## Tests
- EditMode: `TaleTests` (every mission can start, every speaker exists, saving).
- `Kaalvan.Editor.StoryCheck.Run`: plays all told missions from the first to the last step. It puts the player at each place, so it does not judge the walk, the difficulty or the feeling.
