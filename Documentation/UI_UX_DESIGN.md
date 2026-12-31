# UI / UX Design

The 1974 version is in `Archive_1974/`. Everything here is a design; only the joystick, look area, Examine, Run, Jump and Pause exist in the prototype.

## 1. Rules

1. The forest fills the screen. Anything not needed fades out.
2. Every touch target is at least 48 dp, with 8 dp gaps, inside the safe area.
3. The game never tells the player where the tigress is.
4. No information by colour alone. No information by sound alone.
5. Period look: paper, pencil, ink. No modern icons such as GPS arrows.

## 2. Screen flow

```
Start → Main menu ─ Continue / New story / Free roaming / Settings / Credits and sources
                         │
                       Game ─ Journal (Map, Story, Signs, Animals, Bag)
                         └─ Pause (Resume, Save, Settings, Leave)
```

Free roaming should open after M09. Until that mission exists it is open from the start. There is no character selection: the player is Corbett.

## 3. In the game

```
┌──────────────────────────────────────────────────────────────┐
│ stamina ▬▬▬▬                                [Journal] [Pause] │
│                    objective (fades)                         │
│                                                              │
│                                                   [Observe]  │
│                       [ Examine ]            [Aim]           │
│                                                    [Climb]   │
│    ( ◯ )                                   [Crouch]          │
│   joystick          cartridges ▮▮▮                 [RUN]     │
└──────────────────────────────────────────────────────────────┘
```

| Element | Behaviour |
|---|---|
| Health and stamina | Fade when full. Low health shows as slower movement and breath |
| Food and water | Free roaming only (SPEC-27). Two small bars under the map; they blink red when low |
| Words of people | Above the head of the speaker, with his role. In the middle of the picture when he is out of sight and speaks to the player |
| **Heart** | No number. Heard, felt, and seen as a soft pulse at the screen edge |
| **Cartridges** | Drawn one by one. Shown while aiming, loading or low |
| Main button | One place that changes: Examine, Talk, Climb, Build, Load |
| Observe | Hold still to look closely; sounds get a direction mark |
| Aim | Sights over the barrel. Fire appears only while aiming |
| Wind | Grass and mist first; small optional mark in Observe |
| Jump | Automatic at small gaps; no separate button, to save space |

## 4. Controls

| Action | Touch | PC (testing) |
|---|---|---|
| Move | Left stick: a little is walk, far is jog | WASD |
| Look | Drag right half | Mouse |
| Run, crouch | Buttons | Shift, C |
| Hold breath | Keep Fire pressed; release fires | Hold left mouse |
| Journal, back | Button, Android Back | J, Esc |

**Hold and release** gives one deliberate shot and prevents accidental firing. Sliding the finger away cancels.

## 5. Journal

| Page | Content |
|---|---|
| Map | Hand-drawn. Shows places visited or told about. The player's place and direction are always shown (owner's wish, SPEC-24, R-24.20); there is also a small map in the corner. People and places of daily use have pictures, explained beside the map (SPEC-27) |
| Story | Current mission in Corbett's words, earlier events, history notes |
| Signs | Found signs, sketched, with animal, direction and freshness as the player judged |
| Animals | Drawing, habits, where the vital areas lie, evidence label |
| Bag | Few things with weight; no crafting grid |

The page **"What is true"** separates documented, reconstructed and invented content for every mission. This is important for a historical game.

## 6. Supply post and village work
A ledger page: work offered, credit earned, goods, delivery day. Marked "This part is fiction". No timers, no advertisements, no real money.

## 7. Settings
Quality · 30 or 60 FPS · sensitivity · left-handed layout · larger text · subtitles for speech and sounds · **heartbeat sound, vibration and pulse separately** · soft outline on signs · aim help · reduced distress (softer imagery) · language · five sound sliders.

## 8. Screen sizes and interruptions
Test at 16:9, 18:9, 19.5:9, 20:9 and tablet 4:3. A call, Home or lock pauses at once. After M11's shots, returning resumes at the pause screen, never in the middle of a charge.

## 9. First ten minutes
Everything is taught inside M00 to M02, one action at a time: look, walk, talk, observe. No weapon is used before M04.
