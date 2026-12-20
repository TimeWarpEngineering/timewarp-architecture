# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8410046af2ae07acf0a6db01ed3cae1fec2f61cc..89232721299e3683e11d60255d7827285c8839c9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: open

- Location: tools/dev-cli/services/browser-cert-preflight.cs:5

Opportunity. The rewritten Design region drops reasoning that the code still follows. It no longer says: why the import uses trust "P,," and the nickname aspnetcore-localhost-<THUMBPRINT> (they match dotnet's own NSS import); why the check uses `certutil -V -u V` (SSL server verify, the check UnixCertificateManager makes for Chromium) and not `-L -n`, which only proves the nickname exists; how the dev certificate is chosen (newest NotAfter with DevCertificateOid, the one Kestrel serves); and the no-certificate path (NoCertificateLines: print `dotnet dev-certs https --trust` and say the next run prints the certutil lines, task 629 review M2). Trigger (produced): a maintainer changing FixCommands or IsTrustedAsync has no record of why these values were chosen. Impact: the intent behind values the code keeps is lost, so a later edit could swap in `-L` or different trust flags without knowing why they were picked. Fix: add these 3–4 short sentences back to the new Design region, next to the new Chromium path-selection text, and keep the run-command.cs Design line in step (it now also does the thumbprint comparison and the `chromium --version` probe). Recurrence: none mechanical; Design-region upkeep under tw-agent-context-regions.

## Reviewer notes

I checked the diff against task.md's four requirements and three checklist items, and against the Goal restatement (a verbatim copy, so no misread). Correctness: ResolveAsync matches the precedence in the cited Chromium sources: an existing legacy ~/.pki/nssdb, then an existing $XDG_DATA_HOME/pki/nssdb (default ~/.local/share), then on a fresh profile legacy only for a Chromium identified as older than 146, otherwise XDG. That avoids creating a shadow legacy database. The DOTNET_DEV_CERTS_NSSDB_PATHS override still returns before the `chromium --version` probe, and the non-Linux return is unchanged. IsTrustedAsync exports the certificate under the expected nickname, compares its thumbprint, then runs `certutil -V -u V`. If certutil is missing, the Win32Exception still reaches the certutilMissing branch in run-command; a CryptographicException from parsing the PEM goes to the existing outer catch. nssDbExists now checks cert9.db, so an empty directory gets `certutil -N`. All remediation text uses the one resolved path, shell-quoted. ChromiumMajorAsync probes only the `chromium` binary (google-chrome prints 'Google Chrome N', which does not parse). That matters only for a fresh profile with a Chrome older than 146, a constructed case in December 2026, so I raised no finding. The Aspire trace and the decision not to inject DOTNET_DEV_CERTS_NSSDB_PATHS are in work.md Notes, as the task asks. Tests: the resolution test covers every directory and version case plus the override; the temporary NSS test covers missing, untrusted, trusted and stale entries; when certutil is absent it skips silently, the same way other tests in the repo skip. Recorded gates: build, the targeted test, check-version, template-smoke, audit and a manual Chromium 159 smoke run; that is enough. One nit (M1): the Design region rewrite dropped reasoning the code still follows.
