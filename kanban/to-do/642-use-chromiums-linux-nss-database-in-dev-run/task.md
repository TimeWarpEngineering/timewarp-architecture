# Use Chromium's Linux NSS database in dev run

## Description

On Linux, `dev run` checks and prints certificate import commands for `~/.pki/nssdb`. Chromium 146 and later default to `~/.local/share/pki/nssdb` and continue to use the legacy database when it already exists. Creating a legacy database on a modern-only profile can redirect Chromium away from its existing trust entries.

On the reported Chromium 159 workstation, the modern database already contained the local CA. It lacked the dashboard certificate even though curl verified the endpoint. Both the dashboard and the app URLs opened by `dev run` should be trusted in the affected browser.

## Requirements

- Resolve the effective Chromium NSS path once for Linux preflight checks and remediation. Cover modern-only profiles, legacy precedence, and fresh profiles. Preserve support for older Chromium where applicable and document the evidence used to choose the path.
- Use that same database in all guidance, including any initialization and import commands. Preserve existing trust entries and avoid creating a shadow legacy database on a modern profile. Keep the non-Linux behavior and the explicit `DOTNET_DEV_CERTS_NSSDB_PATHS` override, including its preflight skip.
- Verify the current ASP.NET development certificate by fingerprint and verify its SSL server trust in NSS. A matching nickname alone is insufficient.
- Trace Aspire's automatic trust behavior for its dashboard and app startup. Evaluate whether passing a resolved `DOTNET_DEV_CERTS_NSSDB_PATHS` to the relevant child process aligns automatic trust with Chromium, with the caller's override taking precedence. Record the observed behavior and the resulting fix or remediation.

## Checklist

- [ ] Update Linux database selection, verification, and remediation together.
- [ ] Add regression coverage for modern-only, legacy, both-present, neither-present, explicit override, and missing, stale, or untrusted cert entries. Isolate test databases from workstation profiles.
- [ ] Verify a normal `dev run` on an affected Chromium setup for the dashboard and app HTTPS endpoints, plus the established build and template smoke gates.

## Notes

- Preflight paths and remedy commands are in `tools/dev-cli/services/browser-cert-preflight.cs`. Linux override and trust check are in `tools/dev-cli/endpoints/run-command.cs`.
- [Chromium Linux certificate management documentation](https://chromium.googlesource.com/chromium/src/+/main/docs/linux/cert_management.md)

## Session

- Created: 01a292c6-4898-7f30-be90-571e89f5be89 (2026-12-20)
