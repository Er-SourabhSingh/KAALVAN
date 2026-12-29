# Android Optimisation

**All numbers are targets. None has been measured on a real phone.** The emulator cannot measure speed; it runs our 300 m prototype at about 3 FPS because it translates ARM code.

## 1. Target

| | Baseline ("Low") | High |
|---|---|---|
| Phone | 4 GB RAM, 64-bit, Android 10 | 8 GB or more |
| FPS | 30 steady | 60 where stable |
| Resolution scale | 0.70 | 1.0 |
| Game memory | Under 1.4 GB | Under 2.5 GB |
| Download | Under 1 GB | Same |

4 GB may prove too little for a realistic 5 × 5 km world. The test corner at stage 1 decides; the fallback is a 6 GB minimum.

## 2. Where time goes (33 ms per frame, aim for 25 ms)

| Part | Budget |
|---|---|
| Player, camera, UI | 3 ms |
| Animals and people | 4 ms |
| Loading in background | 2 ms |
| Preparing drawing (CPU) | 8 ms |
| Everything else | 3 ms |
| Reserve against heat | rest |

The graphics chip works in parallel and also has 25 ms.

## 3. The big world

| Problem | Solution |
|---|---|
| 25 km² cannot stay in memory | 100 squares; load the current one and near neighbours (at most 9), drop those further away |
| Pauses while loading | Load over many frames; start 150 m before the border |
| Far mountains | One light model of the whole area, always loaded |
| Unity Terrain is slow on weak phones | Edit as Terrain, **ship as meshes** with 3 detail levels |
| Millions of trees | Place by rule from a small file; draw with instancing; picture cards beyond about 60 m |
| Oak forest hides the view | Good: use it. Hidden-object culling, dense near walls of leaves |
| Shadows | Sun shadow to 25–40 m; beyond that, darkness painted into the ground |
| Light | Baked for buildings; time of day by blending; no real-time global light |
| Fog | Distance fog plus a few soft planes |

## 4. Assets

- Textures: ASTC; 1024 for most, 2048 only for tiger and player hands with rifle; shared atlases.
- Tigress 12,000 triangles, other animals 3,000–6,000, main people 10,000, crowd 1,500 and flat figures far away.
- Fur is texture and a few cards, never strands.
- Transparent leaves are expensive: solid shapes near, few layers.
- Audio limits: see `AUDIO_DESIGN.md` section 9.

## 5. Heat and battery
Cap at 30 FPS by default. After 20 minutes lower the resolution before the frame rate falls. No GPS, no network.

## 6. Android build
ARM64, IL2CPP, API 29 or later, Vulkan with OpenGL ES 3 as backup, 16 KB pages, signed AAB with Play Asset Delivery if needed. See `TECHNICAL_ARCHITECTURE.md` section 17.

## 7. Measuring

| When | What |
|---|---|
| Each stage | Same 5-minute walk, three runs, middle result |
| Before each new area | Empty area first, then with plants, then animals |
| Before release | 30 minutes, battery and heat, two phone brands |

**A phone is needed for this.** Without a test phone (Q-08) stage 1 can be built but not approved.
