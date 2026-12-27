# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a3d6b5c2a91e048458edc86335b00caabfb19db9..e59f6ec2714ff2433efaf3908c0f761ae77b60d2
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/container-apps/aspire/aspire-tests/global-usings.cs:7

Violation. The change edits an `#if(web)` region that ships in generated apps, but round 1's recorded validation covered only the default variant. Trigger (produced): generating an app with `--web false`. Impact: a web-off compile error would not show until the nightly matrix run, after merge. Fix: run `./bin/dev template-smoke --variant SmokeNoWeb` and record the result. Fixed in 9c5a68cd7: work.md now records that variant passing, with 0 warnings and 0 errors in the Release build and both moved usings kept in the generated global-usings.cs. No source change was needed. Recurrence: the nightly matrix already covers this.

## Reviewer notes

Reviewed the delta from a3d6b5c2a to e59f6ec27, the updated Results in work.md, the template-smoke variant table, the template.json exclusions, and the product diff again for context.

Delta: no product file changed. Commit 9c5a68cd7 records the web-off template smoke, and the other commits are host kitchen updates.

M1: fixed. `SmokeNoWeb` is defined in tools/dev-cli/services/template-smoke/template-smoke-matrix.cs:57 as `--web false`. The new test file is not in the template.json exclusions for aspire-tests, so that variant does compile it with the two usings the change moved out of the `#if(web)` region. The record names the command, the outcome and what to expect.

Product change: still correct. Unsafe methods are not retried, GET keeps its retries, and the suppression is limited to one call. No check was silenced or weakened to close M1.

Plan alignment: the restatement matches the task, with no misread.

Conclusion: no open findings; disposition is clean.
