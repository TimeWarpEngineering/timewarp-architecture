# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: Directory.Packages.props:32
- Description: Violation from round 1, resolved on this delta. Commit `d5388b99a` moves `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` from `4.0.0-beta.23` to `4.0.0-beta.24` (lines 32–33) beside the Aspire pin, and round 1 had no record of why. Trigger: that commit, on a merge-base that still has beta.23. The fix pass put the lines back on beta.23; `ganda repo audit --fix` (`package-pin-currency`) bumped them to beta.24 again. The product tree since `d0db751a4` is unchanged, so the pins on disk are `4.0.0-beta.24`, `<AspireVersion>` is `17.0.2`, and the EntityFrameworkCore suffix is `preview.1.26615.6`. Impact of the old gap (a central pin with no stated reason) is closed: `## Results` names the audit check as the reason, says `aspire update` did not propose Nuru, and lists every `PackageVersion` line that commit moves. The task 389 comment already accepts any 4.0.0 beta. The recorded build, aspire-tests, matrix smoke, and audit ran on this same pin tree.
- Suggestion: None remaining. Keeping the audit bump and recording it is the fix. Restoring beta.23 does not survive `package-pin-currency`.
- Source: general
- Disposition notes: Fixed in `1bc109009`. Round 1's heading stays `Status: open` because that round is frozen; this file is the live ledger.

## Duplicates / conflicts

- One reviewer. M1 is the round 1 finding, carried forward and marked fixed. No new ids.

## Evidence

The launch prompt listed no screenshots under `evidence/`. The kitchen has no image files. No screenshot was opened. This round judged the post-fix diff (`work.md`, the round 1 disposition note), `Directory.Packages.props` lines 17, 32–33, and 150, the `d5388b99a` package diff, and the `## Results` / `### How to validate` record.
