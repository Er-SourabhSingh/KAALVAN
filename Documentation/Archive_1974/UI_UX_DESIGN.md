# UI / UX Design

Reference canvas 1920 × 1080, landscape. Sizes in `dp` (about 1/160 inch), so they are the same physical size on every phone.

## 1. Rules

1. Thumbs cover the bottom corners, so important information goes to the top or centre.
2. Touch targets: at least 48 dp, main actions 64–80 dp, at least 8 dp apart.
3. The HUD hides what is not needed.
4. Any screen is at most 3 taps from the game.
5. Android Back always means "go back one step".
6. Nothing is explained by colour alone.
7. Everything stays inside `Screen.safeArea` (camera holes, rounded corners).

**Style:** field notebook for menus; thin white lines with dark outline for the HUD.
**Fonts:** a readable sans-serif for text (Noto Sans family, OFL licence to be confirmed) and one handwritten font for titles only. Minimum text size 14 sp.

## 2. Navigation

```
Boot → Main Menu ─┬─ Continue ────────────────→ Loading → Game
                  ├─ New Game → Character ────→ Loading → Game
                  │              └ Customise
                  ├─ Play with Friends (M10) → Sign in → Lobby → Loading → Game
                  ├─ Profile
                  └─ Settings, Credits

Game ─┬─ Pause ─ Resume, Save*, Settings, Main Menu     (*only in camp)
      └─ Notebook ─ Backpack | Map | Missions | Evidence | Journal
```

Backpack, map, missions and evidence are **tabs of one Notebook**: one thing to learn.

## 3. In-game HUD

```
┌──────────────────────────────────────────────────────────────┐
│ ♥ ▬▬▬▬▬▬         N · · ▲ · · E            [Notebook] [Pause] │
│ ⚡ ▬▬▬▬▬         Find signs by the river                     │
│ 🍖 💧 (when low)                                             │
│                                                              │
│                          ·                        [Focus]    │
│                    [ Examine ]                [Aim]          │
│                                                    [Jump]    │
│     ( ◯ )                                   [Crouch]         │
│    joystick       [1][2][3][4]                  [RUN]        │
└──────────────────────────────────────────────────────────────┘
```

| Element | Behaviour |
|---|---|
| Health, stamina | Fade out when full for 3 s |
| Hunger, thirst | Shown only below 40%; pulse below 15% |
| Compass | Direction plus mission area |
| Objective | One line; fades after 6 s; tap compass to show again |
| Interaction button | Appears near the centre only when something is usable; shows the verb ("Examine", "Talk") |
| Focus, Aim | Hold or toggle (setting) |
| Fire | Replaces Jump only while aiming; never visible otherwise |
| Danger cue | Vignette, heartbeat and direction mark |

## 4. Controls

**Joystick:** left 40% of the screen; appears where the thumb lands (or fixed, by setting). Outer ring 120 dp, dead zone 12%. Push distance sets walk or jog. RUN is a toggle; it stops when the joystick is released.

**Camera:** drag anywhere on the right half that is not a button. Sensitivity 0.2–3.0 with separate aiming value; optional invert. Based on physical distance, so it feels the same on every resolution.

**Multi-touch:** each finger is tracked by its own ID. Moving, looking and pressing a button work together. A finger that starts on a button never moves the camera.

**Layout editor:** drag, resize (70–150%) and set opacity of buttons. Reset and left-handed presets. Delivered in M9; the structure supports it from M3.

## 5. Screens

### Main menu
Live or still forest scene on the right two-thirds; vertical list on the left third: Continue (first, if a save exists), New Game, Play with Friends (hidden until M10), Profile, Settings, Credits. Version number bottom right.

### Profile / sign-in
Release 1: **no login**. A local profile holds name (3–16 characters), playtime and journal progress. M10 adds "Sign in" only for online play, and playing as a guest stays possible.

### Character selection
```
┌───────────────┬──────────────────────────┬─────────────────┐
│ [Arjun ]      │                          │ Arjun Rawat     │
│ [Meera ]      │     3D character         │ "I know what a  │
│ [ ?    ]      │     (drag to turn)       │  bullet leaves."│
│               │                          │ Tracks stay 25% │
│               │                          │ clearer         │
│ [Back]        │      [Customise]         │     [Choose]    │
└───────────────┴──────────────────────────┴─────────────────┘
```

### Customisation
Same stage. Tabs: Outfit, Head, Pack, Hair, Skin. Swatches with names, not only colour. Undo and Reset. Changes apply immediately to the preview, and are saved only with "Done".

### Loading
Full-screen art, one true field-craft tip and real progress. No fake bar. After 25 s: "Still loading…" instead of a frozen look. On failure: a message and return to the menu.

### Notebook: Backpack
Left 60%: 5 × 4 grid. Right 40%: selected item, description, weight, actions (Use, Assign, Drop). Weight bar at the bottom. **Tap** selects; drag is optional, never required. Dropping important items is blocked with a reason.

### Notebook: Map
Paper map; one finger moves, two fingers zoom. Shows visited areas, camps, mission area and up to 10 player notes. No live animal positions.

### Notebook: Missions
Active mission first with a checklist; then side stories; then finished. "Track" sets the compass target.

### Notebook: Evidence
Cards on the left, theories on the right. Tap a card, then a theory, to link it. The game says "This fits" only after a report to Savitri.

### Settings
Tabs: Graphics (Low, Medium, High, FPS limit), Controls, Sound, Accessibility, Language, Data (delete saves, with confirmation). Changes apply at once. Risky graphics changes return automatically after 10 s if not confirmed.

### Pause
The world freezes in single-player. Resume is largest. "Main Menu" warns about unsaved progress and says how old the last save is. In co-op the world does not stop.

### Multiplayer lobby (M10)
Host: 6-character code with Copy and Share. Player cards (name, character, ready). Start is active when all are ready. Clear messages for: no internet, wrong code, full, different version, host left.

### Dialogue
Lower third: name, text, up to 4 choices each at least 48 dp high. Tap to finish the line, tap again to continue. A log shows earlier lines.

## 6. Screen sizes

| Screen | Behaviour |
|---|---|
| 16:9 (older phones) | Reference layout |
| 19.5:9 to 21:9 | HUD goes to safe edges; menus stay centred, maximum 16:9 width |
| 4:3 tablets, foldables | Same button size in dp; more world visible |
| Small phones under 5.5" | Secondary labels hidden; targets never under 48 dp |

Checked at: 1280×720, 1920×1080, 2400×1080, 2560×1600, 2208×1840.

## 7. First-time experience

No tutorial screens. Controls appear one at a time when first needed in mission 1.1. Hints repeat only if the player is stuck for 20 s. The player can move within 60 s of choosing a character.

## 8. Interruptions

| Event | Response |
|---|---|
| Call, Home button | Pause and autosave |
| Return | Pause screen; never straight into danger |
| Low battery (15%) | One suggestion to use Low graphics |
| Incoming notification | No change |
