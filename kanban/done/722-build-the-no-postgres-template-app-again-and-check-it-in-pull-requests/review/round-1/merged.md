# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6b5ee2a7b9c041e6dc4fda21e59ed1bc7b4d0677..0ffc0e421c25f1b3b9bbfc4051be300dbc0c22d5
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-feature-placement/SKILL.md:276

Opportunity (documentation drift). The skill still says `dev template-smoke` "smokes `SmokeDefault` only; `--matrix` adds each flag-off variant". Trigger (produced): an agent reads this shipped skill after the change. Impact: it contradicts TemplateSmokeMatrix.PullRequestVariants and the updated reference file it links to (references/co-located-jaribu-runfiles.md:133), and the task requires updating any guide that repeats the SmokeDefault-only claim; the checklist item for this is ticked. Fix: say that the default run does all three tiers on SmokeDefault and builds the SmokeNoPostgres solution, and that `--matrix` runs all tiers on every variant. Recurrence: keep the variant list only in the reference file and have SKILL.md point to it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/722-build-the-no-postgres-template-app-again-and-check-it-in-pull-requests/work.md:44

Opportunity (thin recorded result). The timing record does not measure what the task asked for. Trigger (produced): the 12m07s 'before' run also populated caches, while the 11m49s 'after' run came later, so one app appears slower than two. work.md admits the difference shows no speedup, but gives no usable cost for the added build. Impact: the task makes running the builds side by side depend on whether template-smoke becomes the slowest job by more than a few minutes, and the record cannot answer that, so the decision to stay sequential has no evidence. Fix: with warm caches, time `./bin/dev template-smoke --variant SmokeDefault` (the old PR behavior) and `./bin/dev template-smoke` back to back, or record the SmokeNoPostgres portion of one warm run. Put the added time in work.md beside the CI baseline and state the sequential decision from it. Recent CI baseline read with `gh run view`: successful pull request template-smoke jobs took 543s, 609s, 621s and 658s; ci (integration) in those same runs took 669s, 429s, 649s and 665s. The CI 'after' number can only come from the PR's own run.

## Reviewer summary

Reviewed 0ffc0e421 against the task and the implementer's restatement. They match, so there is no misread to record. The code fix is right: the directory-sync application import now sits outside the postgres block, and nothing was excluded or imported twice. The default template smoke, which PR and push CI runs, now builds SmokeDefault and SmokeNoPostgres from one pack, install and package folder. The nightly matrix keeps all eight variants with their app tests. The record shows the regression failing with CS0246 when the import is still inside the guard, then passing after the fix.

Two suggestions are open. M1: skills/tw-feature-placement/SKILL.md still says template smoke runs SmokeDefault only, although the task asked for every guide that repeats this to be updated. M2: the before/after timing compares a run that also populated caches with a later run, so it does not show what the second build costs, and the task uses that number to decide whether to run the builds side by side.

I ran no build, test or audit. I used read-only git and file inspection, and read recent CI job durations with gh. The new job has no CI time yet because no PR is open. The version bump to beta.52 does not conflict with master, which is still at beta.51; the commits this branch is behind touch only kanban files.

## Reviewer detail

fix pass needed for open findings M1, M2
