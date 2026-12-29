# KAALVAN

A story-driven Android wilderness game about tracking, investigation, survival and conservation, set in a fictional Himalayan foothill valley. Originally planned as "Wilderness: The Hunter"; see decision D-13.

**Current state: prototype code written, not yet opened in Unity.** No APK exists and nothing has been tested in the engine or on a phone.

## How this project works

We use **specification-driven development**: every feature gets a written, approved spec before any code. The rules are in [SPEC_DRIVEN_DEVELOPMENT.md](Documentation/SPEC_DRIVEN_DEVELOPMENT.md).

## Read in this order

| # | Document | What it answers |
|---|---|---|
| 1 | [DECISIONS_AND_ASSUMPTIONS.md](Documentation/DECISIONS_AND_ASSUMPTIONS.md) | What needs the owner's approval? What is still unknown? |
| 2 | [GDD.md](Documentation/GDD.md) | What is the game? |
| 3 | [DEVELOPMENT_ROADMAP.md](Documentation/DEVELOPMENT_ROADMAP.md) | In what order do we build it, and how long might it take? |
| 4 | [Specs/README.md](Documentation/Specs/README.md) | Which feature specs exist, and what is their status? |

## All documents

| Area | Files |
|---|---|
| Design | [GDD](Documentation/GDD.md) · [World](Documentation/WORLD_DESIGN.md) · [Story](Documentation/STORY_DESIGN.md) · [UI/UX](Documentation/UI_UX_DESIGN.md) · [Art direction](Documentation/ART_DIRECTION.md) |
| Technical | [Architecture](Documentation/TECHNICAL_ARCHITECTURE.md) · [Asset inventory](Documentation/ASSET_INVENTORY.md) |
| Management | [Roadmap](Documentation/DEVELOPMENT_ROADMAP.md) · [Tasks](Documentation/TASK_TRACKER.md) · [Risks](Documentation/RISK_REGISTER.md) · [Decisions](Documentation/DECISIONS_AND_ASSUMPTIONS.md) |
| Quality | [Test plan](Documentation/TEST_PLAN.md) · [Test cases](Documentation/TEST_CASES.md) · [Execution report](Documentation/TEST_EXECUTION_REPORT.md) · [Bugs](Documentation/BUG_REPORTS.md) |
| History | [Changelog](Documentation/CHANGELOG.md) · [Development log](Documentation/DEVELOPMENT_LOG.md) |

## Next step

1. Install Unity 6.7 LTS with Android Build Support (OpenJDK, SDK and NDK).
2. Connect the phone with USB debugging on.
3. Run `powershell -ExecutionPolicy Bypass -File c:\KAALVAN\Game\Tools\build.ps1`. It sets up, tests, builds and installs the prototype ([SPEC-00](Documentation/Specs/SPEC-00_Two_Day_Prototype.md)).
