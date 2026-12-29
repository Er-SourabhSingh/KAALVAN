# Wildlife AI Design

## 1. Every animal

A small state machine: **Rest, Feed, Move, Drink, Alert, Warn, Flee, Defend, Wounded, Dead**. A daily plan picks places from the habitat map by hour and weather.

| Sense | How it works |
|---|---|
| Sight | Range and angle; movement counts more than shape; reduced by plants, dusk, fog |
| Hearing | Noise spreads as a circle. Dry leaves are loud, soil soft, running louder than walking. Rain and streams hide sound |
| Smell | Wind carries scent downwind. Mist, smoke and grass show the wind |

Awareness rises and falls smoothly from 0 to 1. The animal first freezes, then warns, then runs. It never knows the player's position by magic.

| Situation | Reaction |
|---|---|
| Player still and downwind | Ignored after a while |
| Footsteps | Head up; repeated steps raise alarm |
| Another species' alarm | Raises alertness of all prey nearby |
| Cornered or with young | Bear and boar warn, then charge and leave. They never hunt the player |
| Rain, storm | Shelter; fewer calls |
| Heat of the day | Rest in shade; drink at dusk |
| Gunshot | All flee; area stays quiet for about an hour |

**Wounded:** runs from the shooter, slows, rests, leaves blood; seeks thick cover.

**Predators and prey:** hunts away from the player are decided by dice and shown only as signs: calls, vultures, a carcass. This saves power and feels real.

## 2. The tigress

She is a **character directed by the story**, not an enemy that respawns.

| Rule | Why |
|---|---|
| Before M11 she is never fully seen | As in the chapter |
| Her signs are always true: print size, stride, direction | The player learns to read her |
| She avoids the player, then warns, then considers attack | Real behaviour, chapter E28–E29 |
| No health bar, no boss phases, no music theme that calls her evil | Respect |
| She limps in no scene and roars for no reason | Avoid cliché: her injury is in the teeth |
| After her death, forest sounds return slowly | Ending without triumph |

| Mission | Director's job |
|---|---|
| M02 | Nothing happens. Shadows and calls only |
| M07 | Old signs always half a day behind |
| M10 | Keeps 20–60 m ahead behind cover; growls when the player is quick; dislodges earth at the pool. Standing still at the pool with rifle lowered lets her spring: retry |
| M11 | Fixed route with two break-outs; ledge; rock |

## 3. Cost control

| Distance | Thinking | Animation |
|---|---|---|
| 0–40 m | 5 times a second | Full |
| 40–120 m | Once a second | Reduced |
| Over 120 m | A dot on the habitat map | None |

At most **12 thinking animals** and 6 fully animated ones at once. Birds and insects are effects.

## 4. Fairness
A debug view shows sight, sound and scent. Testers must be able to say *why* an animal fled.
