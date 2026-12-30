# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0ffc0e421c25f1b3b9bbfc4051be300dbc0c22d5..faaafc3ad57ee49e8416d36448e5fc587b2ceb20
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-feature-placement/SKILL.md:275

Opportunity (documentation drift). The skill said `dev template-smoke` smokes `SmokeDefault` only, which contradicted TemplateSmokeMatrix.PullRequestVariants. Fixed in b5ccd7674: it now says all three tiers run on SmokeDefault and the SmokeNoPostgres solution is built, describes the nightly `--matrix --app-tests` run, and links to the reference file for the variant list.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/722-build-the-no-postgres-template-app-again-and-check-it-in-pull-requests/work.md:42

Opportunity (thin recorded result). The before/after timing compared a cache-populating run with a later run, so it did not show the cost of the added build. Fixed in b5ccd7674: work.md records the SmokeNoPostgres portion of one warm run (133.447s), four CI baseline runs with medians of 615s and 657s, and the sequential decision drawn from them (about 748s, 91s over integration). It states that the CI figure is extrapolated and should be checked on the pull request's run.

## Reviewer summary

Round 2 reviewed the fix pass (b5ccd7674, plus the kitchen commit faaafc3ad) against M1 and M2. Both are fixed, and I found nothing new.

M1: the shipped feature placement skill now says the default smoke runs all tiers on SmokeDefault and builds the SmokeNoPostgres solution, and that the nightly run covers every variant. This matches TemplateSmokeMatrix.PullRequestVariants and the build-only path in the runner. A search of the guides, skills, workflow and CLI comments found no remaining claim that pull requests run SmokeDefault alone.

M2: work.md now measures the added build inside one warm run at 133 seconds. It sets that beside four CI baseline runs, with medians of 615s for template-smoke and 657s for ci (integration). The estimate of about 748s, 91s longer than integration, supports keeping the builds sequential under the task's threshold.

I ran no build, test or audit. The recorded fix pass results cover the change: build, template smoke, skill lint and audit all passed. I added the review disposition (clean) to the Results in work.md. The restatement still matches the task, so there is no misread to record.

Follow-up: the CI time after the change is an estimate from a workstation measurement. Compare the template-smoke and ci (integration) durations on the pull request's own run once it exists.
