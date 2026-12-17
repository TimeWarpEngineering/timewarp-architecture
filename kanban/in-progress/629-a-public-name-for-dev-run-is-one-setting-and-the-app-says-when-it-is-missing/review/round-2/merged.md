# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tools/dev-cli/endpoints/run-command.cs:199
- Description: Violation. A failed `dotnet user-secrets list` was reported as an unset public name.
- Suggestion: When the list does not succeed and the environment variable is unset, print a warning that the AppHost user secrets could not be read, and still print the setup command.
- Source: general
- Disposition notes: Fixed in `910a8c348`. `ReportPublicUrlAsync` lists secrets only when `Ingress__PublicUrl` is unset. A non-zero exit prints `PublicUrlPreflight.UnreadableSecretsReport` and returns (run-command.cs:199-202). A throw, including the list timeout, uses the same report (run-command.cs:214-216). The line starts with the unreadable-secrets warning, includes the reason, and ends with the setup command. `Report_Given_.UnreadableSecrets_Should_WarnAndPrintTheCommand` asserts that shape and that the line does not contain "No public name".

### M2 — Severity: bug — Status: fixed
- File: tools/dev-cli/endpoints/run-command.cs:228
- Description: Violation. `dev run` stayed silent about Chromium when it could not name a current ASP.NET dev certificate.
- Suggestion: When the thumbprint is null, print the Chromium warning and `dotnet dev-certs https --trust`, and say that the next `dev run` prints the certutil lines once a thumbprint exists.
- Source: general
- Disposition notes: Fixed in `910a8c348`. A null thumbprint prints `BrowserCertPreflight.NoCertificateLines` and returns (run-command.cs:228-236). Those lines are the warning, `dotnet dev-certs https --trust`, and the next-run sentence (browser-cert-preflight.cs:53-59). The method still writes nothing. `FixCommands_Given_.NoCertificate_Should_PrintTrustCommandAndNameTheNextRun` asserts the three lines.

### M3 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/public-url-preflight.cs:102
- Description: Opportunity. An absolute URL whose host is an IP was treated as a passkey host, and `WebAuthnOptionsValidator` rejects an IP literal.
- Suggestion: Warn and add no `AllowedRpIds` entry unless the host is a DNS name. Use the same check in the preflight and the AppHost.
- Source: general
- Disposition notes: Fixed in `910a8c348`. `PublicUrlPreflight.PasskeyHost` and `IngressResource.PublicPasskeyHost` return null unless `Uri.HostNameType` is `Dns` and the host is not localhost (public-url-preflight.cs:102-106, ingress-resource.cs:399-403). The warning text says "public DNS host name". `Report_Given_.IpLiteralUrl_Should_WarnAndAddNoPasskeyHost` covers the IPv4 and IPv6 literals. `PublicUrlPasskeyHostModel_Given_.RunMode_Should_AddNoPasskeyHostWithoutAPublicHost` now includes `https://203.0.113.10`. A targeted `dotnet run --file /tmp/task-629-host-check.cs` compared `HostNameType` with `Uri.CheckHostName` on the host the code would pass (IPv4, IPv6, DNS, underscore, trailing dot). IPs are not `Dns` on either check, so the validator's IP rejection is covered. No further gap on those samples.

### M4 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/endpoints/run-command.cs:247
- Description: Opportunity. The Chromium check was `certutil -L -n`, which succeeds whenever the nickname exists.
- Suggestion: Treat the certificate as trusted only when `certutil -V -u V -n` succeeds. On failure, print `FixCommands`. Name `-V -u V` in the Design region.
- Source: general
- Disposition notes: Fixed in `910a8c348`. The call uses `BrowserCertPreflight.VerifyArguments` (`-d sql:<db> -V -u V -n <nickname>`, browser-cert-preflight.cs:61-62). A successful verify still returns before `FixCommands`; a failed verify still prints them (run-command.cs:246-268). The Design region names `-V -u V` and says `-L -n` is only nickname presence. `FixCommands_Given_.Verify_Should_CheckSslServerTrustNotNicknamePresence` asserts the arguments. Compared with published `UnixCertificateManager.IsCertificateInNssDb`: a non-Firefox database uses `-V -u V`, and `TryAddCertificateToNssDb` imports that database with trust `P,,`, which `FixCommands` still prints.

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:16
- Description: Opportunity. The Design region said the rows were six choices, all dismissable, and that sentences do not name settings.
- Suggestion: Describe the choice rows as dismissable and point at the passkey-host paragraph for the validation row.
- Source: general
- Disposition notes: Fixed in `910a8c348`. The choice-row sentence now says those rows are dismissable and do not name settings, and it points at the passkey-host paragraph (authentication-setup-checklist-application.cs:16-19). That paragraph still describes `passkey-host-not-allowed` as the not-dismissable validation row (lines 38-45). Comment only.

## Duplicates / conflicts

- One reviewer. Prior ids carried forward. Nothing new to collapse.

## Evidence

No screenshots were listed under `evidence/`. None were opened.

Read for this round: `task.md`, `work.md` (`## Goal (implementer restatement)`, `## Notes`, `## Spec corrections`, `## Results`, `### How to validate`, `## Learnings`), `review/round-1/merged.md`, and the `910a8c348` diff (`run-command.cs`, `public-url-preflight.cs`, `browser-cert-preflight.cs`, `ingress-resource.cs`, `authentication-setup-checklist-application.cs`, `public-url-preflight-tests.cs`, `public-url-passkey-host-model-tests.cs`). Also `WebAuthnOptionsValidator` (`web-authn-options-validator-application.cs:36`) and published `UnixCertificateManager.IsCertificateInNssDb` / `TryAddCertificateToNssDb` (https://source.dot.net/Microsoft.AspNetCore.Server.Kestrel.Core/src/aspnetcore/src/Shared/CertificateGeneration/UnixCertificateManager.cs.html).

Targeted command, one suspected bug: `dotnet run --file /tmp/task-629-host-check.cs`. Reason: `HostNameType` might still classify a host as DNS when `Uri.CheckHostName` (the validator) does not, so an IP or other rejected host would be passed to `AllowedRpIds`. Result: the sampled IPv4 and IPv6 URLs are not `Dns` on either API; the sampled DNS names match. The suspicion was not confirmed.

Build, `./bin/dev test`, and `ganda repo audit` were not re-run. The fix-pass record in `work.md` covers them.
