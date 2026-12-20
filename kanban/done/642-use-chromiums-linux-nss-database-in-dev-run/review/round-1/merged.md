# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8410046af2ae07acf0a6db01ed3cae1fec2f61cc..89232721299e3683e11d60255d7827285c8839c9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: tools/dev-cli/services/browser-cert-preflight.cs:5

Opportunity. The rewritten Design region drops reasoning that the code still follows. It no longer says: why the import uses trust "P,," and the nickname aspnetcore-localhost-<THUMBPRINT> (they match dotnet's own NSS import); why the check uses `certutil -V -u V` (SSL server verify, the check UnixCertificateManager makes for Chromium) and not `-L -n`, which only proves the nickname exists; how the dev certificate is chosen (newest NotAfter with DevCertificateOid, the one Kestrel serves); and the no-certificate path (NoCertificateLines: print `dotnet dev-certs https --trust` and say the next run prints the certutil lines, task 629 review M2). Trigger (produced): a maintainer changing FixCommands or IsTrustedAsync has no record of why these values were chosen. Impact: the intent behind values the code keeps is lost, so a later edit could swap in `-L` or different trust flags without knowing why they were picked. Fix: add these 3–4 short sentences back to the new Design region, next to the new Chromium path-selection text, and keep the run-command.cs Design line in step (it now also does the thumbprint comparison and the `chromium --version` probe). Recurrence: none mechanical; Design-region upkeep under tw-agent-context-regions.

## Reviewer summary

Round 1 review of task 642 at 89232721299e3683e11d60255d7827285c8839c9, which changes Linux `dev run` to pick Chromium's real NSS database instead of always using ~/.pki/nssdb. I read the diff of browser-cert-preflight.cs, run-command.cs and public-url-preflight-tests.cs, plus task.md and the work.md record.

What the change does now:
- ResolveAsync follows Chromium's order. An existing legacy directory wins, then the XDG one ($XDG_DATA_HOME/pki/nssdb, default ~/.local/share/pki/nssdb). On a fresh profile only a Chromium identified as older than 146 gets legacy; an unknown version gets XDG, so no shadow legacy database is created.
- DOTNET_DEV_CERTS_NSSDB_PATHS still skips the check before the version probe runs, and the non-Linux early return is unchanged.
- IsTrustedAsync exports the certificate stored under the expected nickname, compares its thumbprint, then runs `certutil -V -u V`, so a name match alone no longer passes.
- The init and import commands, the missing-database message and the no-certificate lines all use the one resolved path, shell-quoted. "Database exists" now means cert9.db exists, so an empty directory gets `certutil -N`.
- The Aspire automatic-trust trace and the decision not to inject DOTNET_DEV_CERTS_NSSDB_PATHS (it would replace default discovery, including Firefox) are recorded in work.md Notes.

Tests cover every case the checklist names: modern-only, legacy, both present, neither present (145, 146, unknown), the default XDG path, the override, and missing, untrusted, trusted and stale entries in a temporary NSS database. Missing-certutil skips silently, the same way other tests in the repo skip. The implementer's restatement copies task.md exactly, so there is no misread to record.

I ran no gates. The implementer records `./bin/dev build`, the targeted test file, check-version, template-smoke and `ganda repo audit --fix` as passing, plus a manual Chromium 159 smoke run in a throwaway HOME. That record covers the change.

Finding M1 (nit, open): the rewrite of the Design region in browser-cert-preflight.cs dropped reasoning the code still follows — why the "P,," trust flags and dotnet's nickname, why `-V -u V` rather than `-L`, how the dev certificate is chosen (newest NotAfter with the dev-cert OID), and what the no-certificate path does. It needs one short fix pass to put that back. No bugs found.

## Reviewer detail

fix pass needed for open findings M1
