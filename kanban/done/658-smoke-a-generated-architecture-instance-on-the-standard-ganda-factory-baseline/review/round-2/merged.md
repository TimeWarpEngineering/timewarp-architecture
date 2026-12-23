# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bb5125f2425eb3f15a05b64db0534e3956d2bba0..b151c04d1fad3108aba0d0dc24131717f769779e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 1 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/658-smoke-a-generated-architecture-instance-on-the-standard-ganda-factory-baseline/work.md:36

Violation of the recorded-proof contract: round 1 found no recorded end-to-end run of the committed script. Fixed: How to validate now records the single documented command at commit d564ccc833a745fed3cda764bb99953318e0c729, with exit 0 and `Factory import smoke passed` as the final line. The script is unchanged between that commit and HEAD, and the artifacts/template-smoke timestamps start after the commit. The run's own log was not available to check.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:51

Opportunity. Nothing tracked the mismatch between the template and the Ganda factory baseline that the script works around. Fixed: task 661 is filed on master, and its title states both options and the removal of the workarounds. Results and releasing.md name the id and say to delete the sample copy and the sed edit once it is resolved. The card's empty body is recorded separately as M5.

### M3 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: documentation/developer/guides/factory-smoke.sh:1

Opportunity. The smoke is Bash, while skills/tw-runfiles/SKILL.md prefers runfiles, and it hard-codes TemplateSmokeRunner's output paths. Wontfix: Bash is kept on purpose. The script header and Results say it keeps the disposable Git environment and gh shim outside the CLI under test, across the expected self-install failure and the CLI replacement. Results also names the dependency on the runner's hive and SmokeDefault paths. This is the documented exception round 1 offered.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:35

Opportunity. The guide paragraph was wrapped unevenly and Results did not mention the version bump. Fixed: the paragraph is rewrapped to match the page, and Results states the move from 2.0.0-beta.46 to 2.0.0-beta.47 and that the released-version check prompted it.

### M5 — Severity: nit — Status: wontfix

- Axis: general

Opportunity. Follow-up task 661 was filed with only a title. On master its task.md still has the template placeholders `[Brief description of the task]`, `Item 1`, `Item 2` and `[Additional context]`. Trigger (produced): launching 661 as it stands. Impact: the walk would have no checklist to implement or review against. Fix: write its description and checklist from round 1 M2 and the 'Local factory import smoke' section of releasing.md. Recurrence: an audit check could reject a published card that still has the template placeholders. Wontfix on this task: the card is outside this branch, and its title plus those two sources already state the decision to make. A human should write the spec before launching 661.

## Reviewer summary

I reviewed the fix pass (bb5125f24..b151c04d1) for task 658. No finding is open, so the review is done with accepted exceptions.

- M1 is fixed. Results now records one run of the documented command at d564ccc83, with exit 0 and `Factory import smoke passed` as the last line. The script has not changed since that commit. The smoke artifact timestamps start after the commit, which fits the record. I did not see the run's own log.
- M2 is fixed. Follow-up task 661 exists on master, and both Results and releasing.md name it.
- M3 is wontfix. The smoke stays in Bash on purpose, and the script header and Results give the reason.
- M4 is fixed. The paragraph is rewrapped and Results explains the version bump to beta.47.
- M5 is a new nit, marked wontfix here. Task 661 has only a title, and its description and checklist are still template placeholders. The card is outside this branch.

Follow-up for a human: write the description and checklist of task 661 before launching it.

The implementer restatement matches the task, so there is no misread to record. I ran no build, test, audit or smoke; this round was read-only inspection. I added the review disposition to Results in work.md and wrote review/disposition.md. Both are unstaged for the host.
