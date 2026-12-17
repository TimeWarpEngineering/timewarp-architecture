# Review framework — task 633

**Date:** 2026-12-18
**Host task:** kanban/in-progress/633-update-aspire-to-17-0-2/
**Diff scope:** branch `task/633-update-aspire-to-17-0-2` vs `master` (merge-base `1f8479c236fdbf9c967f20571d1ca3f154fff45d`), commits `6bd203de1`, `d5388b99a`, `04da84306`. Product diff is `Directory.Packages.props`, three AppHost Design-region notes, and `agent-link-delegation-tests.cs`.
**Plan / brief:** `task.md` — set `<AspireVersion>` to 17.0.2, set the EntityFrameworkCore preview suffix to the 17.0.2 build, keep other `aspire update` edits only when needed and record them, refresh 17.0.1 Design-region notes, and pass `dev template-smoke --matrix`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer-claude session `07f1ff14-25fc-4135-a042-3d8f518b905c` (recorded in `work.md`). Review oracle: grok, 2026-12-18; the launch prompt carries no reviewer session id.

## Budget (by-diff)

- Lines changed: 108
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2 scope

Re-review the delta after the round 1 land `d0db751a4`: `1bc109009` (M1 reason in `work.md` and the round 1 disposition note) and `ef5cb1ae3` (session land). Git numstat for that range is 20 insertions and 1 deletion, both under this kitchen. No product file changes. Prior open id: M1. The host budget line above stays as recorded.
