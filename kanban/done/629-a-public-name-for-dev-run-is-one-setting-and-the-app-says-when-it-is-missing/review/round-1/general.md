# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/629-a-public-name-for-dev-run-is-one-setting-and-the` vs `master`, against `task.md` and `## Goal (implementer restatement)` in `work.md`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Run mode now copies the host of `Ingress:PublicUrl` onto `WebAuthnOptions__AllowedRpIds__0`, the sign-in client turns the typed "Host not allowed" problem into a message that names the page host, and Admin → Setup grows a not-dismissable row from an in-memory sighting list. The readme, `tw-deploy`, and the `dev run` preflight cover the proxy. The recorded build, skill lint, check-version, audit, and the seven named test files are present and match the change. Two `dev run` failure paths still tell the operator the wrong thing or nothing: a failed AppHost secrets list is reported as "no public name", and a Linux machine with no current ASP.NET dev certificate gets no Chromium instructions on that run.

## Issues

### Issue 1 — Severity: bug
- File: tools/dev-cli/endpoints/run-command.cs:195
- Description: Violation. A failed `dotnet user-secrets list` is reported as an unset public name. Trigger: `listCommandOutput.Success` is false and `Ingress__PublicUrl` is unset. `ReadPublicUrl` then receives a null secrets list, and `Report` prints "No public name" with `warning` false (line 199), so the line is not even yellow. Impact: the operator is told the setting is absent and is given the set command, while the AppHost store was never read. `AiPreflight.WarningLead` treats that same failure as "secrets could not be read" and still prints the command as a warning. The exception catch on line 201 covers a throw, including the list timeout; a non-zero exit from `WithNoValidation().CaptureAsync` does not throw.
- Suggestion: When the list does not succeed and the environment variable is unset, print a warning that the AppHost user secrets could not be read, and still print `SetupCommand`. Do not call `Report(null, …)`, which asserts the setting is unset. Recurrence: a dev-cli test that passes `Success: false` into the same branch `WarnIfAiKeyMissingAsync` already distinguishes.
- Status: open

### Issue 2 — Severity: bug
- File: tools/dev-cli/endpoints/run-command.cs:215
- Description: Violation. `dev run` stays silent about Chromium when it cannot name a current ASP.NET dev certificate. Trigger: `FindDevCertificateThumbprint` returns null (empty CurrentUser My store, store open failure, or every dev certificate already expired). The method returns before `BrowserCertPreflight.Lead` and `FixCommands`. Impact: requirement 5 asks `dev run` to trust the dashboard certificate for Chromium or to print exactly what to run. On a first Linux run the certificate is created later, inside `aspire run`'s "Trusting certificates" step, which still skips `~/.pki/nssdb` when that directory does not exist (`BrowserCertPreflight` Design). The dashboard then shows `ERR_CERT_AUTHORITY_INVALID` and the terminal has no certutil commands until a later `dev run`, after the certificate exists. The twe-002 case (certificate already in the store, database missing) is handled.
- Suggestion: When the thumbprint is null, still print the Chromium warning and `dotnet dev-certs https --trust`, and say that the next `dev run` prints the certutil lines once the certificate has a thumbprint. Keep the "do not write the NSS database" rule. Recurrence: a pure function on `BrowserCertPreflight` for the no-certificate message, asserted beside `FixCommands_Given_`.
- Status: open

### Issue 3 — Severity: suggestion
- File: tools/dev-cli/services/public-url-preflight.cs:98
- Description: Opportunity. An IP URL is treated as a public passkey host. Trigger: `Ingress:PublicUrl` is `https://203.0.113.10` (or any absolute URL whose host is an IP). `PasskeyHost` returns the IP, `Report` says passkeys are allowed there, and `IngressResource.PublicPasskeyHost` (`ingress-resource.cs:396`) sets `WebAuthnOptions__AllowedRpIds__0` to that IP. Impact: `WebAuthnOptionsValidator` rejects an IP literal (`UriHostNameType.Dns` only) and web-server fails `ValidateOnStart`. Before this change `Ingress:PublicUrl` was only a dashboard link, so the same value did not stop the app. A non-absolute URL and a localhost URL already warn and add no host.
- Suggestion: Treat a host that is not a DNS name the same way as a localhost URL: warning, no `AllowedRpIds` entry. Share that check with `PublicPasskeyHost` so the preflight and the AppHost agree. Recurrence: one case on `PublicUrlPasskeyHostModel_Given_` and one on `Report_Given_`.
- Status: open

### Issue 4 — Severity: suggestion
- File: tools/dev-cli/endpoints/run-command.cs:226
- Description: Opportunity. The Chromium check asks only whether the nickname exists. Trigger: `~/.pki/nssdb` exists and `certutil -L -n aspnetcore-localhost-<thumbprint>` exits 0, including when that nickname is present with trust flags that do not make it a trusted SSL peer. Impact: `dev run` prints nothing, and Chromium can still show `ERR_CERT_AUTHORITY_INVALID`. `UnixCertificateManager.TryAddCertificateToNssDb` uses `-t "P,,"` for a non-Firefox database (the printed command matches that) and checks Chromium with `certutil -V -u V`, not `-L`. `-L` is the Firefox existence check in that file, because Firefox has no matching `-V` usage. No local command was run; the comparison is the published source at https://source.dot.net/Microsoft.AspNetCore.Server.Kestrel.Core/src/aspnetcore/src/Shared/CertificateGeneration/UnixCertificateManager.cs.html (list vs verify, around the `GetNssDb` trust check and `TryAddCertificateToNssDb`).
- Suggestion: When the database exists, treat the certificate as trusted only when `certutil -V -u V -n <nickname>` succeeds. A non-zero verify should print `FixCommands`. Recurrence: the check stays in `WarnIfBrowserCertUntrustedAsync`; a note in `BrowserCertPreflight`'s Design region should name `-V -u V` so the next edit does not put `-L` back.
- Status: open

### Issue 5 — Severity: nit
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:16
- Description: Opportunity. The Design region still says the rows below are six choices and all are dismissable, and that sentences name who can get in and do not name settings. The catalog now starts with `passkey-host-not-allowed`, which is not dismissable, and its sentence names hosts. The later paragraph at line 37 states the real rule. A later edit that "fixes" the row to match the earlier sentence would make the validation row dismissable.
- Suggestion: Say the choice rows are dismissable, and point at the passkey-host paragraph for the one validation row. Recurrence: the sentence lives in the same Design region as the catalog, so one edit keeps them together.
- Status: open
