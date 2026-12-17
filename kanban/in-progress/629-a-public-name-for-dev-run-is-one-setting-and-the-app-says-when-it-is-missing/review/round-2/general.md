# Round 2 — general
**Date:** 2026-12-17
**Scope reviewed:** Delta since round 1 only: commit `910a8c348` (M1–M5) and the kitchen line in `0dd9ced16`. `tw-review-standards` Evidence policy and Review rubric. The whole-task diff was not re-reviewed.

## Summary

The fix pass closes the five round-1 findings. A failed AppHost user-secrets list warns and prints the setup command. A missing ASP.NET dev certificate prints the Chromium trust step. An IP-literal `Ingress:PublicUrl` adds no passkey host in the preflight and in the AppHost. Chromium trust is `certutil -V -u V`, the check `UnixCertificateManager` uses for a non-Firefox NSS database. The checklist Design region describes the validation row. The recorded fix-pass build, the two test classes, and audit cover that delta. No new issues.

One targeted command checked a suspected mismatch between `Uri.HostNameType` and `Uri.CheckHostName` (the validator). It did not confirm a bug. See Evidence in `merged.md`. Build, test, and audit were not re-run.

## Issues

<!-- None. -->
