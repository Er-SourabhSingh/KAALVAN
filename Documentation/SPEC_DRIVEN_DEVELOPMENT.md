# Specification-Driven Development

The spec is the source of truth. Code exists to satisfy a spec. If code and spec disagree, one of them is a bug, and we decide which before continuing.

## The cycle

| Step | What happens | Who | Output |
|---|---|---|---|
| 1. Specify | Describe *what* the feature does and how we will know it works | AI drafts | Spec, status `Draft` |
| 2. Clarify | Resolve every open question in the spec | Owner answers | Spec, status `In Review` |
| 3. Approve | Owner says "approved" | Owner | Spec, status `Approved` |
| 4. Plan | Break the spec into small tasks | AI | Rows in `TASK_TRACKER.md` |
| 5. Implement | Build one task at a time | AI writes code; owner does Unity Editor steps | Code, status `In Progress` |
| 6. Verify | Run the spec's test cases on PC and on a phone | Owner on device; AI where possible | Rows in `TEST_EXECUTION_REPORT.md` |
| 7. Close | All "Must" requirements pass; docs updated; Git tag | Both | Status `Verified` |

## Rules

1. No feature code without an `Approved` spec.
2. Each requirement has an ID and can be tested. "Feels good" is not a requirement; "reaches run speed within 0.3 s" is.
3. Changing an approved spec needs the owner's approval and a line in that spec's change history.
4. Each requirement maps to at least one test case.
5. A test is `Passed` only if someone ran it. Record the date, build and device. Otherwise it is `Not Run`.
6. Tuning values (speeds, ranges, damage) live in data assets. The spec gives starting values; changing one during tuning needs a changelog line, not a new approval.
7. Experiments ("spikes") may skip the spec, but have a time limit, live outside `main`, and are deleted afterwards. Only the lesson is kept.
8. Later specs stay `Draft` until the milestone before them ends, because what we learn will change them.

## ID format

| Item | Format | Example |
|---|---|---|
| Spec | `SPEC-<milestone>` | `SPEC-02` |
| Requirement | `R-<milestone>.<number>` | `R-02.04` |
| Test case | `TC-<milestone>.<number>` | `TC-02.04` |
| Task | `T-<milestone><number>` | `T-0204` |
| Bug | `BUG-<number>` | `BUG-0001` |
| Decision | `D-<number>` | `D-05` |
| Risk | `RSK-<number>` | `RSK-03` |

Commit messages name the task: `T-0204: add camera collision`.

## Priorities

- **Must**: the milestone cannot close without it.
- **Should**: expected; the owner may defer it.
- **Could**: only if time remains.

## Definition of Ready (before coding)

- [ ] Spec approved, with no open questions
- [ ] Every requirement has acceptance criteria and a test case
- [ ] Needed assets identified, with licences checked
- [ ] Performance effect considered

## Definition of Done (before closing)

- [ ] All Must requirements pass on the test phone (from M4, the baseline phone too)
- [ ] No open Critical or High bugs
- [ ] Regression list re-run
- [ ] FPS and memory recorded and within budget
- [ ] Task tracker, changelog and development log updated
- [ ] Commit tagged, e.g. `m02-complete`
