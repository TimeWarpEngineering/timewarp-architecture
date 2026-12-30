# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ffc0e421c25f1b3b9bbfc4051be300dbc0c22d5..faaafc3ad57ee49e8416d36448e5fc587b2ceb20
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-feature-placement/SKILL.md:275

Opportunity (documentation drift). The skill said `dev template-smoke` smokes `SmokeDefault` only, which contradicted TemplateSmokeMatrix.PullRequestVariants. Fixed in b5ccd7674: it now says all three tiers run on SmokeDefault and the SmokeNoPostgres solution is built, describes the nightly `--matrix --app-tests` run, and links to the reference file for the variant list.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/722-build-the-no-postgres-template-app-again-and-check-it-in-pull-requests/work.md:42

Opportunity (thin recorded result). The before/after timing compared a cache-populating run with a later run, so it did not show the cost of the added build. Fixed in b5ccd7674: work.md records the SmokeNoPostgres portion of one warm run (133.447s), four CI baseline runs with medians of 615s and 657s, and the sequential decision drawn from them (about 748s, 91s over integration). It states that the CI figure is extrapolated and should be checked on the pull request's run.

## Reviewer notes

Reviewed the delta since round 1: the skills/tw-feature-placement/SKILL.md edit and the timing and validation record in work.md. The skill text agrees with PullRequestVariants, the runner's buildOnly condition and the nightly workflow command. A search of documentation, skills, workflows, AGENTS.md and the dev CLI found no leftover claim that pull requests run SmokeDefault alone; the remaining `--variant SmokeDefault` mentions in releasing.md and factory-smoke.sh describe a different, explicit command. The timing arithmetic checks out: the medians, the 133s difference, the 748s total and the 91s gap. The gap is under the task's threshold for running the builds side by side. The recorded fix pass gates cover the delta. The product code from round 1 is unchanged, and master has no non-kanban changes since the merge base. No new findings.
