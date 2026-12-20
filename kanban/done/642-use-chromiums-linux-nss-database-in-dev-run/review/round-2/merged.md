# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 89232721299e3683e11d60255d7827285c8839c9..b8dae1ea4471e88ea3203d356ac43884ec23bbb6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/browser-cert-preflight.cs:11

The Design region had dropped the reasons behind the certificate choice (newest unexpired NotAfter with DevCertificateOid), dotnet's nickname and "P,," trust, -V -u V rather than -L -n, and the no-certificate path. Fixed in 81db4d176: those reasons are back, and the run-command.cs Design line now covers the version probe and the thumbprint check.

## Reviewer summary

Round 2 review of task 642 at b8dae1ea4. This round covered only the fix commit 81db4d176, which changes comments only. M1 is fixed.

The Design region in browser-cert-preflight.cs again explains four things:
- How the certificate is chosen: an unexpired one with DevCertificateOid and the latest NotAfter, which matches the code at run-command.cs:298.
- Why the import uses dotnet's nickname aspnetcore-localhost-<THUMBPRINT> with trust "P,,".
- Why the check compares thumbprints before running `certutil -V -u V`, and why `-L -n` alone is not enough.
- That with no certificate, NoCertificateLines prints the trust command and the next run prints the certutil lines.

The Design region in run-command.cs now matches the code. It covers skipping the override, running the `chromium --version` probe only when neither database exists (which matches ResolveAsync), the thumbprint comparison before SSL server verify, and printing repairs without writing anything. No new findings.

I ran no gates. The implementer's round-1-fix record lists `./bin/dev build`, the targeted preflight test file and `ganda repo audit --fix` as passing, which is enough for a comment-only change. I added the round 2 line under `## Review` in work.md and a `### Review disposition` section under `## Results`. Both are left unstaged for the host.
