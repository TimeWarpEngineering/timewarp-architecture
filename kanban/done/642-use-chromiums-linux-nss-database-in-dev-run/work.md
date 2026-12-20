## Session

2026-12-20 · Codex implementer · uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-20T09:55:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fe5c893e-1348-4ba5-a2de-355c17ceadee, max-turns 120, artifacts verdict.json — 2026-12-20T09:58:23Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-20T10:04:09Z

## Goal (implementer restatement)

Use Chromium's Linux NSS database in dev run
- Resolve the effective Chromium NSS path once for Linux preflight checks and remediation. Cover modern-only profiles, legacy precedence, and fresh profiles. Preserve support for older Chromium where applicable and document the evidence used to choose the path.
- Use that same database in all guidance, including any initialization and import commands. Preserve existing trust entries and avoid creating a shadow legacy database on a modern profile. Keep the non-Linux behavior and the explicit `DOTNET_DEV_CERTS_NSSDB_PATHS` override, including its preflight skip.
- Verify the current ASP.NET development certificate by fingerprint and verify its SSL server trust in NSS. A matching nickname alone is insufficient.
- Trace Aspire's automatic trust behavior for its dashboard and app startup. Evaluate whether passing a resolved `DOTNET_DEV_CERTS_NSSDB_PATHS` to the relevant child process aligns automatic trust with Chromium, with the caller's override taking precedence. Record the observed behavior and the resulting fix or remediation.
- Update Linux database selection, verification, and remediation together.
- Add regression coverage for modern-only, legacy, both-present, neither-present, explicit override, and missing, stale, or untrusted cert entries. Isolate test databases from workstation profiles.
- Verify a normal `dev run` on an affected Chromium setup for the dashboard and app HTTPS endpoints, plus the established build and template smoke gates.
- Preflight paths and remedy commands are in `tools/dev-cli/services/browser-cert-preflight.cs`. Linux override and trust check are in `tools/dev-cli/endpoints/run-command.cs`.
- [Chromium Linux certificate management documentation](https://chromium.googlesource.com/chromium/src/+/main/docs/linux/cert_management.md)
- Read-only check on 2026-12-20: Chromium 159 uses the existing modern NSS database on this workstation. The legacy directory is absent. The modern database contains the local root CA but has no entry under the current ASP.NET development certificate nickname.
- Chromium 146 and later give the existing legacy directory precedence, then use the XDG data directory (`XDG_DATA_HOME`, default `~/.local/share`). See [Chromium NSS path selection](https://github.com/chromium/chromium/blob/main/crypto/nss_util.cc#L37-L63).
- Preserve caller configuration when evaluating automatic trust. Check whether an injected .NET override replaces default NSS discovery, including Firefox, before using it.
- Verify both HTTPS endpoints in Chromium using a disposable HOME and XDG directories with a separate browser profile. Use ordinary certificate verification and leave the workstation trust stores untouched.
- Created: 01a292c6-4898-7f30-be90-571e89f5be89 (2026-12-20)

- Restore the rationale for NSS trust checks and align the run command Design region (round 1 M1).

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- [Chromium's Linux instructions](https://chromium.googlesource.com/chromium/src/+/main/docs/linux/cert_management.md) and [crypto/nss_util.cc](https://github.com/chromium/chromium/blob/main/crypto/nss_util.cc#L37-L63) give the existing legacy directory precedence from 146 onward. An existing modern profile stays modern. With neither directory, use legacy for an identified pre-146 Chromium. Unknown versions default to XDG to avoid creating a shadow database.
- In a disposable HOME, SDK 11.0.101 `dotnet dev-certs https --trust --verbose` imported into the test Firefox profile and skipped the existing XDG database. With DOTNET_DEV_CERTS_NSSDB_PATHS pointing at a third test database, the trace showed only that database. Injecting this variable into Aspire would replace default discovery. Leave caller settings intact and offer a targeted, additive import instead.
- Aspire 17.0.2 logged NativeCertificateToolRunner during “Trusting certificates” before building the AppHost. It reported partial OpenSSL trust because SSL_CERT_DIR lacked the disposable trust directory. The XDG database remained empty. Dashboard and ingress served the same SHA-1 fingerprint AF387B39A4E6A157D2237EEE8E4A65855D21995E as the disposable ASP.NET certificate.
- Chromium 159.0.8154.112 with a separate user-data directory and disposable HOME and XDG directories returned ERR_CERT_AUTHORITY_INVALID on both ports. After the printed certutil import and browser restart, ordinary headless navigation returned Aspire dashboard HTML on 42049 and TimeWarp.Architecture HTML on 33043. No legacy directory appeared. DcpPublisher__RandomizePorts=true avoided another AppHost on the standard ports. No certificate bypass or workstation trust edits.

## Results

Linux `dev run` now checks the ASP.NET certificate fingerprint and SSL server trust in the NSS database Chromium uses for the dashboard and app. The warning and shell commands use that same path, initialize missing databases, and preserve existing trust entries. Explicit NSS overrides still skip preflight.

### How to validate

- Smoke with `./bin/dev run` in an isolated Linux HOME with a current dev certificate and empty XDG NSS database. Open the dashboard and ingress in Chromium, apply the printed import, restart Chromium and reopen both.
- Expect both endpoints to load without certificate errors and no new legacy directory. Confirmed on Chromium 159.
- `./bin/dev build` passed with zero errors and warnings after correcting IDE0008 in the test.
- `./bin/dev test tests/tools/dev-cli-tests/public-url-preflight-tests.cs` passed both classes, including the temporary NSS checks. This project test has no standalone JARIBU_MULTI guard.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `./bin/dev template-smoke` passed the default generated app build, standalone tests and all three aggregators.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Round 1 fix (M1)

Restored the Design notes on certificate selection, dotnet's NSS import settings, SSL server verification and first-run guidance. The run command now documents the fresh-profile version probe and thumbprint check. Only comments changed in the CLI.

- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/tools/dev-cli-tests/public-url-preflight-tests.cs` passed both classes.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

Round 2 (general axis, effort 1) at b8dae1ea4 checked the round 1 fix. M1 is fixed and no findings are open.
