# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 89232721299e3683e11d60255d7827285c8839c9..b8dae1ea4471e88ea3203d356ac43884ec23bbb6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/browser-cert-preflight.cs:11

The Design region had dropped the reasons behind the certificate choice (newest unexpired NotAfter with DevCertificateOid), dotnet's nickname and "P,," trust, -V -u V rather than -L -n, and the no-certificate path. Fixed in 81db4d176: those reasons are back, and the run-command.cs Design line now covers the version probe and the thumbprint check.

## Reviewer notes

Reviewed the delta 892327212..b8dae1ea4 (commit 81db4d176, comments and work.md only). Checked each restored Design sentence against the code: the certificate selection filters NotAfter > Now and keeps the latest one (run-command.cs:298); Nickname and FixCommands use aspnetcore-localhost-<THUMBPRINT> and "P,,"; IsTrustedAsync exports with -L -n -a, compares the thumbprint, then runs -V -u V; NoCertificateLines matches the description. The new run-command.cs Design text matches ResolveAsync, which probes chromium --version only when neither database directory exists. M1 is fixed and there are no new findings.
