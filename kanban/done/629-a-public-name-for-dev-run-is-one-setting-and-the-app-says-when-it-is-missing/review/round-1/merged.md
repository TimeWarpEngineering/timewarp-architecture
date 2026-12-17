# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tools/dev-cli/endpoints/run-command.cs:195
- Description: Violation. A failed `dotnet user-secrets list` is reported as an unset public name. Trigger: `listCommandOutput.Success` is false and `Ingress__PublicUrl` is unset. `ReadPublicUrl` then receives a null secrets list, and `Report` prints "No public name" with `warning` false (line 199). Impact: the operator is told the setting is absent while the AppHost store was never read. `AiPreflight.WarningLead` treats that same failure as unreadable secrets. The catch on line 201 covers a throw, including the list timeout; a non-zero exit from `CaptureAsync` does not throw.
- Suggestion: When the list does not succeed and the environment variable is unset, print a warning that the AppHost user secrets could not be read, and still print the setup command. Do not call `Report(null, …)`. Recurrence: a dev-cli test on that branch, the same split `WarnIfAiKeyMissingAsync` already makes.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: tools/dev-cli/endpoints/run-command.cs:215
- Description: Violation. `dev run` stays silent about Chromium when it cannot name a current ASP.NET dev certificate. Trigger: `FindDevCertificateThumbprint` returns null. The method returns before the warning and the certutil commands. Impact: on a first Linux run the certificate is created later by `aspire run`, which still skips a missing `~/.pki/nssdb`. The dashboard shows `ERR_CERT_AUTHORITY_INVALID` and this run never says what to run. The case where the certificate is already in the store and the database is missing does print the commands.
- Suggestion: When the thumbprint is null, print the Chromium warning and `dotnet dev-certs https --trust`, and say that the next `dev run` prints the certutil lines once a thumbprint exists. Do not write the NSS database. Recurrence: a `BrowserCertPreflight` message asserted beside `FixCommands_Given_`.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/public-url-preflight.cs:98
- Description: Opportunity. An absolute URL whose host is an IP is treated as a passkey host. Trigger: `Ingress:PublicUrl` is `https://203.0.113.10`. `PasskeyHost` and `IngressResource.PublicPasskeyHost` (`ingress-resource.cs:396`) both accept it, and the preflight says passkeys are allowed. Impact: `WebAuthnOptionsValidator` rejects an IP literal and web-server fails at startup. A non-absolute URL and a localhost URL already warn and add no host.
- Suggestion: Warn and add no `AllowedRpIds` entry unless the host is a DNS name. Use the same check in the preflight and the AppHost. Recurrence: one model test and one `Report_Given_` case.
- Source: general
- Disposition notes:

### M4 — Severity: suggestion — Status: open
- File: tools/dev-cli/endpoints/run-command.cs:226
- Description: Opportunity. The Chromium check is `certutil -L -n <nickname>`, which succeeds whenever the nickname exists. Trigger: `~/.pki/nssdb` exists and the nickname is present with trust flags that are not a trusted SSL peer. Impact: `dev run` prints nothing while Chromium can still show `ERR_CERT_AUTHORITY_INVALID`. Published `UnixCertificateManager` adds a non-Firefox certificate with `-t "P,,"` (the printed command matches) and checks Chromium with `certutil -V -u V`. `-L` is its Firefox existence check. No local command was run; the comparison is https://source.dot.net/Microsoft.AspNetCore.Server.Kestrel.Core/src/aspnetcore/src/Shared/CertificateGeneration/UnixCertificateManager.cs.html
- Suggestion: Treat the certificate as trusted only when `certutil -V -u V -n <nickname>` succeeds. On failure, print `FixCommands`. Name `-V -u V` in `BrowserCertPreflight`'s Design region.
- Source: general
- Disposition notes:

### M5 — Severity: nit — Status: open
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:16
- Description: Opportunity. The Design region says the rows below are six choices, all dismissable, and that sentences name who can get in and do not name settings. The catalog now starts with `passkey-host-not-allowed`, which is not dismissable and names hosts. The paragraph at line 37 states the real rule.
- Suggestion: Describe the choice rows as dismissable and point at the passkey-host paragraph for the validation row.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed under `evidence/`. None were opened. The review read the branch diff, `task.md`, `work.md` (`## Goal`, `## Notes`, `## Spec corrections`, `## Results`, `### How to validate`), and the call sites those files name (AppHost ingress, passkey selector and sightings, ceremony client, setup checklist, `dev run` preflights, readme, `tw-deploy`).
