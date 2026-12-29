# Development Roadmap

**Nothing here starts before the owner approves the planning.** The 1974 roadmap is in `Archive_1974/`.

## 1. Honest size

The full brief is work for a team over years. For one beginner without budget it is only possible in stages where **each stage is a finished, playable result**.

| Stage | Content | Hours (guess) | At 15 h/week |
|---|---|---|---|
| 0. Approval | Decisions answered, sources and test phone found | 20 | 2 weeks |
| **1. The proof** | One 100 × 100 m corner in final quality: 1 person, 1 deer, sound, heartbeat, 30 FPS | 150 | 10 weeks |
| **2. The last stand** | F3–G4 (1 × 1 km), M11 with our own tigress model and three cartridges | 460 | 31 weeks |
| 3. The blood trail | M10, tracking, companion, save | 250 | 17 weeks |
| 4. Champawat | M08, M09, M12, village, crowd, dialogue | 450 | 30 weeks |
| 5. Pali | M00–M07, M13 | 450 | 30 weeks |
| 6. Free roaming | Whole map, wildlife, climbing, machan, village work | 500 | 33 weeks |
| 7. Release | Phones, languages, testers, store | 200 | 13 weeks |
| **Total** | | **about 2,480** | **about 3 years** |

These are guesses by the assistant, not measurements. Add 40% for surprises: about **4½ years** at this pace. After stage 1 we replace them with real speed.

**Recommendation:** approve stages 0 to 2 now. Stage 2 can be shown to people as a short, complete experience. Decide on the rest with that result in hand.

Climbing and machan come late because the chapter does not need them. If the owner wants them early, a simple tree lookout can move to stage 3 (about 25 hours).

## 2. Order inside each stage
Approved spec → grey shapes → rules and tests → animation → art → sound → phone test → owner plays → commit and tag.

## 3. Gates

| Gate | After | Question | If no |
|---|---|---|---|
| G1 | 1 | Does it look believable at 30 FPS on a 4 GB phone? | Fewer plants, shorter view, smaller textures; then simpler style |
| G2 | 1 | Does our own tiger walk look alive in grey? | Simplify the style (D-22) |
| G3 | 2 | Do testers feel fear and understand the shots? | Fix before new content |
| G4 | 3 | Can a stranger follow the trail without help? | Fix tracking |
| G5 | 5 | Is the whole story good and correct? | Reader's corrections first |

Stop and reduce scope at 150% of a stage's estimate.

## 4. What the prototype gives us
Player movement, touch input, camera, simple deer, footprints, mission steps and the build script can be reused after review. Its looks, its deer species and its story are replaced.
