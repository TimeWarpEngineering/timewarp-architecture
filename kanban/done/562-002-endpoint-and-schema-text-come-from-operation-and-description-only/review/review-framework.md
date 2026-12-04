# Review framework — task 562-002

**Date:** 2026-12-04
**Host task:** kanban/in-progress/562-002-endpoint-and-schema-text-come-from-operation-and-description-only/
**Diff scope:** branch `task/562-002-endpoint-and-schema-text-come-from-operation-and` vs `master` (commits through `bf57cbf0f`). Product diff is committed. Untracked kitchen files under `review/` are this round.
**Plan / brief:** OpenAPI summary and description come only from `[Operation]` (`Description` and `Details`). Schema and parameter text comes from `[Description]`, with the `I*Details` fallback. XML doc fallbacks, the AdditionalFile pass, and the runtime XML reader are removed. FastEndpoints.OpenApi still reads `<assembly>.xml` when one sits beside a loaded assembly, so host and test bins no longer receive one.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review grok `66b6398f-91a0-4798-91d1-cfd183fe7751` (ganda `2986472`); implementer-claude `bbfa786a-2beb-462b-aae0-465bf902b8d7`

## Round 2

**Date:** 2026-12-04
**Diff scope:** same branch vs `master`. Product delta since round 1 is `tests/analyzers/timewarp-architecture-sourcegenerator-tests/contracts-generator-test-fixture.cs` (`a3fe36cb8`). Later commits are kanban land and a merge of `origin/master`.
**Session IDs:** review grok `5e927e44-b927-469a-8890-082b31433bd0` (ganda `3110317`); implementer-claude `eb2661e8-8e59-4529-9051-306705ae72c0`

## Budget (by-diff)

- Lines changed: 2124
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
