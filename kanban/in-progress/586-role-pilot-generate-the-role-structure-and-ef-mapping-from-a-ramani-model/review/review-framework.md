# Review framework — task 586

**Date:** 2026-12-10
**Host task:** kanban/in-progress/586-role-pilot-generate-the-role-structure-and-ef-mapping-from-a-ramani-model/
**Diff scope:** branch `task/586-role-pilot-generate-the-role-structure-and-ef` vs merge-base `f7f99fe94351dc78fcd95fb6bba2d3eab514410d` (master). 21 files, +777 / −233. Product scope is the Role model split, the class-model golden, `dev regenerate-generated`, and the Decision 5 text.
**Plan / brief:** task 586 card (Requirements, Proof, Goal restatement) and task 580 `rfc/rfc.md` Decisions 3C, 4B, 5, 6, Q2 (a), Q3, plus the Role generated-output sketch.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** implementer-claude session a0103f69-89d5-447b-8e17-dea099d51c76; reviewer grok session 01a25fee-dede-7123-a64d-a9f298e78b8a

## Budget (by-diff)

- Lines changed: 100
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-10
**Diff scope:** delta since round 1, `af32a3cc9..HEAD` (fix `330eb459c` plus the land commit). Product change is five comment lines in `source/container-apps/web/features/admin/roles/roles-model.cs`.
**Effort:** 1 (general only). The Budget section above is this round (100 lines, turn cap 80). Round 1 was effort 3 (1010 lines, turn cap 200); that budget was replaced in place by this round's by-diff numbers. The header Effort line still records round 1.
**Reviewer roster:** general
**Session IDs:** reviewer-grok, grok-4.7, 2026-12-10 (session id not exposed to this oracle)
