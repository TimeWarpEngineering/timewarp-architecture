# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6b5ee2a7b9c041e6dc4fda21e59ed1bc7b4d0677..0ffc0e421c25f1b3b9bbfc4051be300dbc0c22d5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-feature-placement/SKILL.md:276

Opportunity (documentation drift). The skill still says `dev template-smoke` "smokes `SmokeDefault` only; `--matrix` adds each flag-off variant". Trigger (produced): an agent reads this shipped skill after the change. Impact: it contradicts TemplateSmokeMatrix.PullRequestVariants and the updated reference file it links to (references/co-located-jaribu-runfiles.md:133), and the task requires updating any guide that repeats the SmokeDefault-only claim; the checklist item for this is ticked. Fix: say that the default run does all three tiers on SmokeDefault and builds the SmokeNoPostgres solution, and that `--matrix` runs all tiers on every variant. Recurrence: keep the variant list only in the reference file and have SKILL.md point to it.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/722-build-the-no-postgres-template-app-again-and-check-it-in-pull-requests/work.md:44

Opportunity (thin recorded result). The timing record does not measure what the task asked for. Trigger (produced): the 12m07s 'before' run also populated caches, while the 11m49s 'after' run came later, so one app appears slower than two. work.md admits the difference shows no speedup, but gives no usable cost for the added build. Impact: the task makes running the builds side by side depend on whether template-smoke becomes the slowest job by more than a few minutes, and the record cannot answer that, so the decision to stay sequential has no evidence. Fix: with warm caches, time `./bin/dev template-smoke --variant SmokeDefault` (the old PR behavior) and `./bin/dev template-smoke` back to back, or record the SmokeNoPostgres portion of one warm run. Put the added time in work.md beside the CI baseline and state the sequential decision from it. Recent CI baseline read with `gh run view`: successful pull request template-smoke jobs took 543s, 609s, 621s and 658s; ci (integration) in those same runs took 669s, 429s, 649s and 665s. The CI 'after' number can only come from the PR's own run.

## Reviewer notes

Import fix: DirectorySync.Application moved from the postgres block to the common usings in web-server/global-usings.cs, with no exclusion and no file-level duplicate. DirectoryEndpoints registers DirectoryMemory and DirectoryStore without a postgres guard, and DirectoryStore falls back to DirectoryMemory.Snapshots when the flag is off.

Runtime proof: the authentication-page browser test opens /admin/directory-sync and sees 'No runs yet' before any route is mocked; only the preview call is mocked. The implementer records that suite passing 61/61 in the generated no-Postgres app, after an earlier run in which two other browser tests failed and then passed on the unchanged binary.

Smoke runner: PullRequestVariants is spread into SmokeMatrix, so the PR list and the nightly list share one definition. buildOnly applies only to the default run, so --variant, --matrix and --app-tests keep every tier. A failed SmokeNoPostgres build still sets exit code 1, and the recorded regression run shows that. The pre-build generated-app assertions still run for the build-only app.

Site-map test: leaving out the directory route is not a weakened check. NavigationDestinations.IsAvailable hides that route when directory sync is unavailable, this host has no Entra configuration, and the Design region and Results state the reason.

Version and drift: beta.52 is the required bump because beta.51 is published. Master is still at beta.51, and the commits this branch is behind touch only kanban files.

Open: one shipped skill still describes the old coverage (M1), and the timing record does not isolate the cost of the added build (M2). The restatement matches the task.
