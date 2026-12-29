# Audio Design

Sound carries the fear in this story: most of the time the tigress is only heard. Audio is built from stage 1, not added at the end.

## 1. Layers

| Layer | Content | Rule |
|---|---|---|
| Bed | Wind, insects, water | Two loops cross-fade by hour and forest type |
| Life | Birds, frogs, distant dogs | Random single calls from real directions |
| Alarm | Langur, barking deer, sambar, pheasant | Only when a true cause exists |
| Player | Steps, cloth, breath, heartbeat | Depends on ground, speed, fear |
| Story | Voices, drums, crowd | Highest priority |
| Music | Very little | Silence is allowed |

## 2. Ambience by time

| Time | Forest | Village |
|---|---|---|
| Morning | Cuckoo, barbet, whistling thrush, light wind | Cattle bells, grinding stone, doors |
| Afternoon | Cicadas, dry leaves, vulture silence | Quiet, flies, a child |
| Evening | Pheasants, deer bark, first crickets | Calls home, bolts closing |
| Night | Owlets, nightjar, frogs, wind | Dogs, whispering, nothing outside |
| Storm | Gusts, thunder, heavy drops on leaves | Rain on slate |

**The silence rule:** when a big cat is near, birds and insects drop to almost nothing over five seconds. The player learns to fear quiet.

## 3. Heartbeat and breath (owner's request)

| Fear | Beats a minute | Sound |
|---|---|---|
| Calm | 65 | Not heard |
| Uneasy | 90 | Soft, low |
| Afraid | 120 | Clear; breath shortens |
| Terror | 150 | Strong; other sounds muffled; aim shakes; vibration |

Raised by growls, fresh signs, darkness, aiming at a predator, low cartridges. Lowered by stillness, daylight, company. Two single beats are played by code at the needed speed, so there is no long file.

## 4. Animals
Every call is tied to a behaviour in `WILDLIFE_AI_DESIGN.md`. The tigress: distant moaning calls (M02), low growls from changing directions (M10), and almost no sound in M11.

## 5. Player

| Ground | Walk | Run | Crouch |
|---|---|---|---|
| Soil | 4 variations | 4 | Use walk, quieter |
| Dry leaves | 4 | 4 | Use walk |
| Rock | 4 | 4 | Use walk |
| Grass, water, wood | 3 each | 3 | Use walk |

Plus climbing, cloth, bag, lever, breech, cartridge in hand.

## 6. Village
Low talk in Kumaoni or Hindi (recorded with volunteers; no nonsense language), cattle, bells, wooden doors and bars, grinding stone, sickles in wheat, water pots, drums.

## 7. Weapons
One heavy, short shot with a long natural echo from the valley. Black powder is deeper and slower than cordite. After a shot the ears ring gently and the forest is silent. Loading is mechanical and close. No film-style booms.

## 8. Music
A few long notes, bansuri-like flute and hudka-style drum for travel and the ending. **None** during M10 and M11 except breath, drums of the beaters and heartbeat. Self-made, or public domain with proof.

## 9. Technical
- Vorbis for loops and speech (streamed), ADPCM for steps and shots (in memory).
- Mono for anything with a direction, stereo only for beds and music.
- At most 24 voices at once; story sounds are never cut.
- Whole game under 150 MB of audio.
- Subtitles for speech **and** for important sounds: "[langur alarm, left]".
- Separate sliders: speech, effects, ambience, music, heartbeat.
