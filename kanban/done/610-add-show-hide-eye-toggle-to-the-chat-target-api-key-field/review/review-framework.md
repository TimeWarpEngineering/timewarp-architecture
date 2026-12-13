# Review framework — task 610

**Date:** 2026-12-13
**Host task:** kanban/in-progress/610-add-show-hide-eye-toggle-to-the-chat-target-api-key-field/
**Diff scope:** branch `task/610-add-show-hide-eye-toggle-to-the-chat-target-api` vs `master` (merge-base `0daeda384`). Product change is `ChatTargetEditor.razor`, `chat-target-editor-key-toggle-tests.cs`, `notification-copy-test-doubles.cs`, and `chat-target-editor-playwright-tests.cs`. Kitchen evidence and `task.md` ride along.
**Plan / brief:** Eye button inside the shared chat-target API key field (Admin → AI and Profile). Masked by default. Click flips `TextInputType` and the Eye / EyeOff icon. Local UI state. Button does not submit. Re-masks when the parent clears the key.
**Effort:** 2 (by-diff, 425 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** implementer-claude sessions `27fa1ecd-039b-4a9d-adb5-7956bc6b717d` and `d0ee96b8-ec20-41dd-8225-d873e742d06b` (2026-12-13). Review oracle: grok, this walk; the harness did not expose a reviewer session id.

## Budget (by-diff)

- Lines changed: 425
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Judge listed `evidence/` screenshots as product pages (title, placement, copy), and name each viewed file under `## Evidence` in `merged.md`
