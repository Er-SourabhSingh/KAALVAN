# Task Tracker

Status: `Todo`, `Blocked`, `In Progress`, `In Review`, `Done`. Effort in hours (estimate).
M1–M3 are broken down fully. Later milestones are listed as single lines, and split when their spec is approved.

## Phase 1: Planning

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0001 | Write planning documents | n/a | Must | n/a | In Review | All files in README exist |
| T-0002 | Owner answers Q-01 to Q-04 | T-0001 | Must | 1 | In Progress | Answers written in decisions file |
| T-0003 | Owner approves or changes D-01 to D-14 | T-0001 | Must | 2 | In Progress | No decision left `Proposed` |
| T-0004 | Owner approves SPEC-01 | T-0002, T-0003 | Must | 0.5 | Todo | Spec status is `Approved` |

## M0: Two-day prototype (SPEC-00)

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0021 | Owner approves SPEC-00 | n/a | Must | 0.2 | Done | Status is `Approved` |
| T-0022 | Owner installs Unity Hub, 6.7 LTS and Android modules | T-0021 | Must | Depends on download | Todo | Editor opens |
| T-0023 | Project, Git and empty APK on the phone | T-0022 | Must | 2 | In Progress | R-00.01 |
| T-0024 | Player and touch controls | T-0023 | Must | 3 | In Progress | R-00.02 |
| T-0025 | Forest builder | T-0024 | Must | 2 | In Progress | R-00.03 |
| T-0026 | Deer | T-0025 | Must | 2 | In Progress | R-00.04 |
| T-0027 | Footprints and examining | T-0026 | Must | 2 | In Progress | R-00.05, R-00.06 |
| T-0028 | Mission and final APK | T-0027 | Must | 2 | In Progress | R-00.07 |
| T-0029 | Test on phone and record | T-0028 | Must | 2 | Blocked | Results recorded |

## Phase 2: Visual design

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0011 | Mood board with sources (V-01) | T-0003 | Should | 3 | Todo | Each image has a source and licence |
| T-0012 | HUD and main menu wireframes (V-02) | T-0003 | Must | 5 | Todo | Owner approves; targets ≥ 48 dp |
| T-0013 | Other screen wireframes (V-02) | T-0012 | Should | 6 | Todo | Every screen in UI document covered |
| T-0014 | Character sheets (V-03) | T-0011 | Should | 6 | Todo | Silhouettes distinguishable |
| T-0015 | Animal search and sheets (V-04) | T-0011 | Must | 8 | Todo | Tiger decision Q-06 made |

## M1: Project foundation

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0101 | Install Unity Hub, Unity 6.7 LTS and Android modules | T-0004 | Must | 3 | Blocked | R-01.01 |
| T-0102 | Create URP project in `Game\` | T-0101 | Must | 1 | Blocked | R-01.02 |
| T-0103 | Set up Git, LFS, `.gitignore` and private remote | T-0102 | Must | 2 | Blocked | R-01.03, R-01.04 |
| T-0104 | Create first folders and assembly definitions | T-0102 | Must | 1 | Blocked | R-01.05 |
| T-0105 | Apply Android player settings | T-0102 | Must | 2 | Blocked | R-01.06 |
| T-0106 | Create three URP quality levels | T-0102 | Must | 2 | Blocked | R-01.07 |
| T-0107 | Create Boot and test scene with FPS display | T-0104 | Must | 3 | Blocked | R-01.08, R-01.09 |
| T-0108 | Create one-click build command | T-0105 | Should | 2 | Blocked | R-01.10 |
| T-0109 | Build, install and test on phone | T-0107 | Must | 3 | Blocked | R-01.11, R-01.12 |
| T-0110 | Gate G1 review | T-0109 | Must | 1 | Blocked | Result recorded |

## M2: Player foundation

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0201 | Build grey-box test course | T-0110 | Must | 4 | Blocked | Course matches SPEC-02 §4 |
| T-0202 | Input actions and `PlayerInputReader` | T-0110 | Must | 4 | Blocked | R-02.01 |
| T-0203 | `PlayerMotor`: walk, jog, run | T-0201, T-0202 | Must | 7 | Blocked | R-02.02, R-02.03 |
| T-0204 | Jump, gravity and landing | T-0203 | Must | 4 | Blocked | R-02.04, R-02.05 |
| T-0205 | Slopes, steps and collision | T-0203 | Must | 4 | Blocked | R-02.06, R-02.07 |
| T-0206 | Cinemachine follow, rotation and collision | T-0203 | Must | 6 | Blocked | R-02.08 to R-02.10 |
| T-0207 | Placeholder character and animation | T-0203 | Must | 6 | Blocked | R-02.11 |
| T-0208 | Fall recovery | T-0204 | Must | 1 | Blocked | R-02.12 |
| T-0209 | Test, tune and close | All M2 | Must | 4 | Blocked | Definition of Done |

## M3: Mobile controls

| ID | Description | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0301 | HUD canvas with safe area | T-0209, T-0012 | Must | 4 | Blocked | R-03.01, R-03.02 |
| T-0302 | Virtual joystick | T-0301 | Must | 6 | Blocked | R-03.03, R-03.04 |
| T-0303 | Touch camera | T-0301 | Must | 5 | Blocked | R-03.05, R-03.06 |
| T-0304 | Action buttons | T-0302 | Must | 4 | Blocked | R-03.07 |
| T-0305 | Interaction system and test objects | T-0304 | Must | 6 | Blocked | R-03.08, R-03.09 |
| T-0306 | Pause, Back button and app lifecycle | T-0301 | Must | 5 | Blocked | R-03.10 to R-03.12 |
| T-0307 | Sensitivity setting that is remembered | T-0303 | Should | 2 | Blocked | R-03.13 |
| T-0308 | Spike: Hindi text rendering (maximum 3 h) | T-0301 | Should | 3 | Blocked | D-12 decided |
| T-0309 | Test on 5 sizes and close | All M3 | Must | 5 | Blocked | Definition of Done |

## Later milestones

| ID | Milestone | Depends on | Priority | Effort | Status | Acceptance criteria |
|---|---|---|---|---|---|---|
| T-0400 | M4 Forest | T-0309, T-0011 | Must | 90 | Blocked | SPEC-04 |
| T-0500 | M5 Wildlife | T-0400, T-0015 | Must | 120 | Blocked | SPEC-05 |
| T-0600 | M6 Tracking | T-0500 | Must | 60 | Blocked | SPEC-06 |
| T-0700 | M7 Survival | T-0600 | Must | 80 | Blocked | SPEC-07 |
| T-0800 | M8 Story | T-0700 | Must | 120 | Blocked | SPEC-08 |
| T-0900 | M9 Characters | T-0800 | Must | 50 | Blocked | SPEC-09 |
| T-0950 | Region 1 content (spec not written) | T-0900 | Must for full story | 400–600 | Blocked | Spec after G4 |
| T-1100 | M11 Optimisation | T-0900 or T-0950 | Must | 80 | Blocked | SPEC-11 |
| T-1200 | M12 Release | T-1100 | Must | 60 | Blocked | SPEC-12 |
| T-1000 | M10 Multiplayer | T-1200 (D-04) | Could | 200 | Blocked | SPEC-10 |

## Idea backlog

New ideas go here instead of into the current milestone.

| Date | Idea | Decision |
|---|---|---|
| | | |
