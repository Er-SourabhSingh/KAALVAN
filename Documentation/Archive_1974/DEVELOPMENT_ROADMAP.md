# Development Roadmap

## 1. Estimates

These are planning guesses, not measurements. They include Unity Editor work, learning by doing and testing, at A-01's 15 hours per week. We correct them after M2 with real data.

| Milestone | Hours | Result you can hold |
|---|---|---|
| M1 Foundation | 20 | An empty scene running on your phone |
| M2 Player | 40 | A character walking, running and jumping |
| M3 Mobile controls | 40 | Full touch control |
| M4 Forest | 90 | A forest that looks good and runs well |
| M5 Wildlife | 120 | Living deer and a dangerous tiger |
| M6 Tracking | 60 | Follow an animal by its signs |
| M7 Survival | 80 | Camps, backpack and needs |
| M8 Story | 120 | **First playable: Chapter 1** |
| M9 Characters | 50 | Arjun or Meera, customised |
| M11 Optimisation | 80 | Smooth on the baseline phone |
| M12 Release | 60 | On Google Play |
| **Subtotal, systems** | **760** | |
| M10 Multiplayer | 200 | Co-op update |

**The 760 hours do not include all Region 1 content.** The other 12 map tiles and Chapters 2–6 are estimated at a further **400–600 hours**, between M9 and M11. They need their own content spec after gate G4.

| Target | Hours | With 40% reserve | At 15 h/week |
|---|---|---|---|
| First playable (M1–M8) | 570 | about 800 | about 53 weeks |
| Release 1 with full story | 1,160–1,360 | about 1,620–1,900 | about 2–2.5 years |
| Release 1 as "Chapter 1" only | 760 | about 1,060 | about 71 weeks |

**Recommendation:** decide between "Chapter 1 release" and "full story" at gate G4, using real speed and player feedback.

## 1a. Two-day prototype (29–30 December)

SPEC-00 comes before M1. It tests tracking with simple shapes in a 300 m forest. Its scripts may shorten M1–M3, M5 and M6, but each milestone still needs its own tests. The estimates above are not reduced until we have results.

## 2. Order

```
M1 → M2 → M3 → M4 → M5 → M6 → M7 → M8 ──G4──→ M9 → [Region 1 content] → M11 → M12 → M10
      │         └ G2: look + speed                                          release   co-op
      └ G1
```

M10 moves after release under D-04. If D-04 is rejected, it returns to its place after M9.

**Phase 2 (visual design)** overlaps: wireframes before M3, forest beauty corner at the start of M4, tiger and deer before M5, characters before M9.

## 3. Milestone rules

- Each milestone starts with an approved spec and ends with the Definition of Done.
- Only one milestone is active at a time.
- Each one ends with an APK on the phone and a Git tag.
- The last 20% of the time is for fixing and testing, never new features.
- At 150% of the estimate we stop and reduce scope together.

## 4. Milestones

| M | Entry condition | Exit in one sentence |
|---|---|---|
| 1 | D-01 to D-14 answered; Q-01, Q-02 known | Repeatable build starts on the phone and is in Git |
| 2 | M1 closed | Player moves without falling through or getting stuck on the test course |
| 3 | M2 closed; HUD wireframe approved | The game is playable by touch on 5 screen sizes |
| 4 | M3 closed; environment assets licensed | Tile C2 holds 30 FPS for 30 minutes |
| 5 | G2 passed | Both species sense, react and move believably |
| 6 | M5 closed | A tester follows a 300 m trail without help |
| 7 | M6 closed | A player survives 2 game days with camp and backpack |
| 8 | M7 closed; Chapter 1 text approved | Chapter 1 can be finished, saved and loaded |
| 9 | G4 passed | Character choice is kept through save and load |
| 10 | G5 passed | Two phones finish mission 1.2 together over mobile data |
| 11 | Content complete | Every budget in architecture §18 is met |
| 12 | M11 closed | The signed build is accepted by Google Play |

## 5. Release preparation (start early)

| When | What |
|---|---|
| M8 | Title and trademark check; list 15–20 possible testers |
| M9 | Create the Play developer account (fee needs approval) |
| M11 | Privacy policy, data safety form, content rating answers |
| M12 | Closed test: at least 12 testers for 14 continuous days, then production request |

## 6. Learning path for the owner

| Before | Learn |
|---|---|
| M1 | Unity Hub, Editor windows, Git basics |
| M2 | GameObject, component, prefab, Inspector; reading simple C# |
| M4 | Terrain tools, LOD, Profiler |
| M5 | Animator, NavMesh |
| M8 | ScriptableObjects, prefab variants |
| Art tasks | Blender: import, scale, reduce, export |
