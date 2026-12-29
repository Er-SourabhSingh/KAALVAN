# SPEC-11: Optimisation

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M11 | Release content complete | n/a |

## 1. Goal
Smooth and cool on the baseline phone. Performance is watched from M1; this milestone is the final polish, not a rescue.

## 2. Method
Measure → find the largest cost → change **one** thing → measure again → record. No change without numbers before and after.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-11.01 | 30 FPS on Low | Must | 95% of frames ≤ 33 ms on the reference walk through all release tiles |
| R-11.02 | 60 FPS on a capable phone | Should | 90% of frames ≤ 16.7 ms |
| R-11.03 | Memory | Must | ≤ 1.4 GB; growth < 50 MB in 60 minutes |
| R-11.04 | Loading | Must | Menu to world ≤ 25 s |
| R-11.05 | Heat | Must | 30-minute session: FPS drop ≤ 15% |
| R-11.06 | Battery | Should | ≤ 20% per hour at 50% brightness on the baseline phone |
| R-11.07 | LOD on all models > 500 triangles | Must | Automatic check lists no exceptions |
| R-11.08 | Texture rules | Must | ASTC, correct maximum size, mipmaps in the world; automatic check |
| R-11.09 | Culling | Must | Occlusion measured in village and ravine; kept only if it helps |
| R-11.10 | Baked light in village interiors | Should | No real-time lamps where baking works |
| R-11.11 | Pools for prints, sound and effects | Must | No object creation peaks in the Profiler |
| R-11.12 | Automatic first quality choice | Must | Reasonable level on 3 different phones |
| R-11.13 | Install size | Must | ≤ 1 GB and within Google Play's limits |
| R-11.14 | Low-memory warning | Must | Unneeded tiles are released; no crash |

## 4. Tools
Unity Profiler, Frame Debugger, Memory Profiler, Project Auditor, Android GPU Inspector where supported.

## 5. Open questions
Is Adaptive Performance useful on the test phones? · Are Addressables needed?

## 6. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
