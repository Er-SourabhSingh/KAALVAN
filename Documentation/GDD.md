# KAALVAN: Game Design Document

Numbers here are starting values for tuning, not final balance. Details per feature are in `Specs/`.

## 1. Overview

| | |
|---|---|
| Title | KAALVAN (D-13; originally "Wilderness: The Hunter") |
| Genre | Open-world tracking, investigation and survival adventure |
| Platform | Android, landscape, offline-capable |
| Camera | Third-person; first-person when aiming or using binoculars |
| Setting | Kaalvan Valley, a fictional part of Kumaon, 1974 (D-02) |
| Players | 1; later 2–4 co-op (D-04) |
| Session length | A useful step forward in 10–20 minutes |

**In one sentence:** you read the forest to find out what is really killing people, then decide what justice looks like.

## 2. Target audience

- **Primary:** Android players aged 16–35 who like story and exploration, and are tired of shooting galleries.
- **Secondary:** wildlife and nature fans, and readers of shikar literature.
- **Design effect:** gentle difficulty options, offline play, mid-range phones, short sessions.

## 3. Pillars

Any feature that serves none of these gets cut.

1. **Read the forest.** Knowledge beats firepower. Tracks, sounds and behaviour are the main "weapons".
2. **Animals are animals.** They have needs, fears and territory. They are not enemies waiting for the player.
3. **The gun is a last resort.** Shooting is rare, tense and has consequences.
4. **Choices leave marks.** Villagers, forest and ending respond to what the player does.

## 4. Core loop

**Minute to minute:** notice → investigate → follow → decide (observe, avoid, scare, dart, shoot, help) → result.

**Session:** take a mission at the ranger post → prepare the backpack → travel → track → resolve → camp or return → gain trust, skills and evidence.

**Campaign:** collect evidence → test theories on the Evidence Board → open new areas → reach one of the endings.

## 5. Characters

Every character can finish the game. Differences are small bonuses, so nobody picks "wrong".

| Character | Background | Bonus | Release |
|---|---|---|---|
| **Arjun Rawat** | Son of a famous shikari; gave up hunting | Tracks stay readable 25% longer | First |
| **Meera Bisht** | Wildlife veterinarian | First aid and darts 25% more effective | First |
| **Kabir Ansari** | Former army signals man | Carries 20% more weight | Later |
| **Tara Negi** | Mountain guide, born in the valley | Climbing and running use 20% less stamina | Later |

**Customisation:** outfit colour, headgear, scarf, backpack, skin tone and hair. Cosmetic only.

## 6. Progression

Experience comes from discovery, evidence, rescues and mission results. **Killing gives no experience.**

| Skill path | Example unlocks |
|---|---|
| Tracker | Estimate track age; judge animal size; notice faint signs |
| Survivor | Slower thirst; better campfires; carry more |
| Guardian | Calm animals from further away; better rescue tools; stronger village trust |

Five levels per path. Max level is reachable in one full playthrough for about two paths, so choices matter.

## 7. World

Region 1 is 2 × 2 km, built in stages (D-03). The player unlocks areas through story and equipment (rope, bridge repair), not invisible walls where avoidable. Full design: `WORLD_DESIGN.md`.

## 8. Wildlife

| Species | Role | Release |
|---|---|---|
| Spotted deer (chital) | Herd prey; its alarm call warns of a tiger | M5 |
| Bengal tiger | Apex predator; the central mystery | M5 |
| Langur | Treetop alarm caller | After first playable |
| Wild boar | Crop raiding; dangerous when cornered | After first playable |
| Leopard, sloth bear, sambar, peafowl | Variety, false leads, ambience | Later |

**Behaviour model:** each animal has *hunger, thirst, tiredness* and *fear*. It senses through sight, hearing and smell (wind). It chooses the most urgent need. Fear always wins.

**Ecosystem, kept simple:** each territory has a population number, not a full simulation. Player actions raise or lower it. Fewer deer means the tiger moves closer to the village. This gives visible consequences at low processing cost.

## 9. Tracking and investigation

- **Signs:** footprints, scat, scratch marks, broken branches, fur, blood, drag marks, carcasses, alarm calls.
- **Each sign tells:** species, direction, age (fresh / hours / old), and with skill: size, speed, injury.
- **Signs age.** Rain destroys footprints faster. Mud keeps them longer; rock shows none.
- **Focus mode:** hold a button to crouch and study. It highlights only signs within 6 m. It does not see through walls.
- **Evidence Board:** collected evidence is linked to theories ("The killer is lame", "There are two killers"). Correct links open new dialogue and endings. Wrong links are allowed and cost time or trust.

## 10. Hunting

Hunting is legal only with a mission permit. Options in every animal encounter:

| Option | Effect |
|---|---|
| Observe or photograph | Evidence, experience, no harm |
| Avoid | Safe if the wind and noise are managed |
| Scare | Fire, noise, warning shot; animal may return |
| Dart | Needs close range, correct dose and patience |
| Shoot | Final. Affects forest health and trust. Restricted ammunition |

- Rifle: bolt action, slow reload, visible sway that settles when still. No aim assist lock-on; mild touch aim smoothing only.
- A wounded animal must be followed. Leaving it raises danger and lowers trust.
- No trophies, no gore, no animal-kill leaderboard.
- Killing outside a permit fails the mission or permanently affects the story.

## 11. Survival

One game day lasts 48 real minutes (1 game hour = 2 minutes).

| Need | Full → empty | When empty |
|---|---|---|
| Health | Only through damage | Rescue sequence |
| Stamina | About 12 s of running | Cannot run or climb |
| Hunger | 96 min (2 game days) | Maximum stamina halves |
| Thirst | 48 min (1 game day) | Slow health loss, never below 10% |

Needs create planning, not nagging. Story difficulty can turn hunger and thirst off.

**Failure:** the player is found and wakes at the last camp or ranger post, losing time and some supplies but never story progress.

## 12. Inventory and equipment

- **Backpack:** 20 slots and a 20 kg limit. Over 80% weight, running costs more stamina.
- **Quick slots:** 4 on the HUD.
- **Categories:** tools, food and water, medical, camping, evidence (weightless), ammunition.
- **Equipment:** torch, binoculars, knife, plaster cast kit, film camera, rope, canteen, rifle, dart gun, firecrackers.
- **Upgrades** are earned through missions and trust, not bought with real money.

## 13. Story and missions

First campaign: **The Man-Eater Mystery**, 6 chapters, 18 main missions. Full design: `STORY_DESIGN.md`.

| Mission type | Example |
|---|---|
| Investigation | Examine an attack site |
| Tracking | Follow a trail before rain removes it |
| Protection | Guard livestock through a night |
| Rescue | Find a lost child; free a snared deer |
| Survival | Cross the ravine in a storm |
| Side stories | Help villagers; map wildlife |

Every mission has a fail state that continues the story or restarts from a checkpoint. None may leave the save stuck.

## 14. NPCs

- Dialogue with choices, at most four options.
- **Village Trust** (0–100) changes prices, information and help.
- **Forest Health** (0–100) changes wildlife numbers and ranger support.
- NPCs have simple day and night positions, not full simulated lives.

## 15. Time, weather and environment

- **Day/night:** changes light, animal activity, NPC positions and danger.
- **Weather:** clear, mist, rain, storm. Rain lowers hearing range and washes tracks. Wind carries scent.
- **Interactions:** collect water, forage, light fires, search, climb marked ledges, cross marked river fords, cut snares.
- **Not planned:** destructible terrain, free climbing, crafting trees, base building.

## 16. Co-op multiplayer (after Release 1)

- 2–4 friends, private session by code. No public matchmaking, no player-versus-player, no open text or voice chat.
- The host's story progress counts. Guests keep experience and items.
- Shared mission objectives and evidence. Each player reads tracks separately, so talking helps.
- A disconnected guest may rejoin within 5 minutes. If the host leaves, the session ends after saving.

## 17. UI, UX and accessibility

UI detail: `UI_UX_DESIGN.md`.

| Need | Options |
|---|---|
| Vision | Text size (3 levels), high-contrast signs, no colour-only information |
| Hearing | Subtitles, sound direction indicator |
| Movement | Resizable and movable buttons, left-handed layout, toggle instead of hold |
| Comfort | Camera sensitivity, camera shake off, FOV 55–75 |
| Difficulty | Story / Hunter / Wild |

## 18. Monetisation

**Release 1: free, or a one-time purchase, with no ads.** The final choice depends on Q-07. Possible later: paid story regions.
**Never:** pay-to-win, loot boxes, energy timers, ads during play, selling trust or endings.

## 19. Not in Release 1

Multiplayer, Regions 2–4, vehicles, crafting trees, base building, PvP, voice acting, iOS, PC, controller support.

## 20. How we judge the first playable

Five people who have not seen the game play for 20 minutes without help:
- At least 4 follow the first trail to its end.
- At least 4 can explain what a track told them.
- At least 3 want to continue.

If this fails, we fix the core before adding content.
