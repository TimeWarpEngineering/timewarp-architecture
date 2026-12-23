# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bb5125f2425eb3f15a05b64db0534e3956d2bba0..b151c04d1fad3108aba0d0dc24131717f769779e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/658-smoke-a-generated-architecture-instance-on-the-standard-ganda-factory-baseline/work.md:36

Violation of the recorded-proof contract: round 1 found no recorded end-to-end run of the committed script. Fixed: How to validate now records the single documented command at commit d564ccc833a745fed3cda764bb99953318e0c729, with exit 0 and `Factory import smoke passed` as the final line. The script is unchanged between that commit and HEAD, and the artifacts/template-smoke timestamps start after the commit. The run's own log was not available to check.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:51

Opportunity. Nothing tracked the mismatch between the template and the Ganda factory baseline that the script works around. Fixed: task 661 is filed on master, and its title states both options and the removal of the workarounds. Results and releasing.md name the id and say to delete the sample copy and the sed edit once it is resolved. The card's empty body is recorded separately as M5.

### M3 — Severity: suggestion — Status: wontfix

- Location: documentation/developer/guides/factory-smoke.sh:1

Opportunity. The smoke is Bash, while skills/tw-runfiles/SKILL.md prefers runfiles, and it hard-codes TemplateSmokeRunner's output paths. Wontfix: Bash is kept on purpose. The script header and Results say it keeps the disposable Git environment and gh shim outside the CLI under test, across the expected self-install failure and the CLI replacement. Results also names the dependency on the runner's hive and SmokeDefault paths. This is the documented exception round 1 offered.

### M4 — Severity: nit — Status: fixed

- Location: documentation/developer/guides/releasing.md:35

Opportunity. The guide paragraph was wrapped unevenly and Results did not mention the version bump. Fixed: the paragraph is rewrapped to match the page, and Results states the move from 2.0.0-beta.46 to 2.0.0-beta.47 and that the released-version check prompted it.

### M5 — Severity: nit — Status: wontfix


Opportunity. Follow-up task 661 was filed with only a title. On master its task.md still has the template placeholders `[Brief description of the task]`, `Item 1`, `Item 2` and `[Additional context]`. Trigger (produced): launching 661 as it stands. Impact: the walk would have no checklist to implement or review against. Fix: write its description and checklist from round 1 M2 and the 'Local factory import smoke' section of releasing.md. Recurrence: an audit check could reject a published card that still has the template placeholders. Wontfix on this task: the card is outside this branch, and its title plus those two sources already state the decision to make. A human should write the spec before launching 661.

## Reviewer notes

I reviewed the delta since round 1: commits d564ccc83 and 750ebff50, which touch the script header, releasing.md and work.md. I also re-read the whole script and the guide section, looked up task 661 on master, and checked how far master has moved.

The script change is comments only, so round 1's logic review still holds. The guide text matches what the script does. Master is four commits ahead with kanban changes only, and it still has version 2.0.0-beta.46, which is tagged, so the bump to beta.47 is still right.

M1, M2 and M4 are fixed. M3 is accepted as wontfix because the reason for Bash is now written down. M5 is new: task 661 has an empty body. I marked it wontfix here because the card is outside this branch.

The restatement matches the task, so there is no misread. I ran no gates and no targeted check command.
