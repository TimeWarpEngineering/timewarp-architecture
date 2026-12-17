# Task 629 work

## Goal (implementer restatement)

Putting a public name (Caddy or another reverse proxy) in front of `dev run` should take one
setting, `Ingress:PublicUrl` in the AppHost user secrets, and when it is missing the app should
say so instead of failing passkey sign-in with an opaque error.

Acceptance:

1. Run mode: when `Ingress:PublicUrl` is set, the AppHost gives web-server that URL's host as an
   allowed passkey RP ID (`localhost` stays allowed). The `passkey-rp-host` parameter is checked
   first; if it already reached web-server in run mode it would be derived instead of a new path.
2. A passkey ceremony asked for on a host that is not allowed shows a sign-in message naming that
   host and saying it is not set up for passkeys. In Development the message also names
   `Ingress:PublicUrl` and prints the exact `dotnet user-secrets set "Ingress:PublicUrl"
   "https://<host>" --id <AppHost id>` command; outside Development it names no setting and no id.
3. Admin → Setup shows a row that cannot be dismissed while the site has been reached at a host
   that is not an allowed passkey host, naming the host; the row clears once that host is allowed.
   The row is a catalog entry in `authentication-setup-checklist-application.cs`. What the site
   has seen is kept in memory for the process lifetime.
4. The readme gets "Put a public name in front of `dev run`": the one setting, the proxy target
   (pinned ingress http port), forwarded headers, a complete Caddy example with the values to swap,
   and the same three facts for any other proxy. `tw-deploy` links to it. `dev run` prints the
   one-line command or offers a dev command that sets it (AiPreflight pattern).
5. The local dashboard opens in a Chromium browser on Linux without a certificate warning, or
   `dev run` prints exactly what to run.
6. Tests: run-mode AppHost model test (`Ingress:PublicUrl` → web-server passkey host), integration
   test for the not-allowed message, checklist test for the row appearing and clearing.
7. Version bump.

## Review

- Round 1: open M1, M2, M3, M4, M5
- Fix pass 1: M1–M5 addressed (see `## Results`, Fix pass 1 changes)
- Round 2: Done
## Notes

- Requirement 1 check: `passkey-rp-host` does not reach web-server in run mode. Only
  `IngressResource.AddPublishedImage` reads it. So run mode gets its own path:
  `AddRunModeProject` sets `WebAuthnOptions__AllowedRpIds__0` to the `Ingress:PublicUrl` host when
  that host is not localhost. The binder appends to the `["localhost"]` default.
- Requirement 2 keeps the 104-031 rule that the 400 never echoes the request host. The problem gets
  a type (`urn:timewarp:problem:passkey-host-not-allowed`) and, in Development only, a
  `development: true` extension. The SPA's `PasskeyCeremonyClient` builds the message from
  `PasskeyHostDefaults` (web contracts) with the host it is on (`NavigationManager.BaseUri`). The
  AppHost id is a template-guid literal, as with `AiChatDefaults.UserSecretsId`, so generated apps
  print their own id (task 622).
- Requirement 3: `PasskeyHostSightings` (in memory, capped at 8 distinct hosts, lower-cased) is
  written by the new scoped `PasskeyRelyingPartySelector`. All eight passkey handlers now call it
  in place of `WebAuthnRelyingPartySelection.Select(RequestHostAccessor..., Options.Value)`: refused
  adds the host, selected removes it. `AuthenticationWiring.RefusedPasskeyHosts` feeds a
  not-dismissable catalog row, `passkey-host-not-allowed`, whose sentence names the hosts. No
  admin control changes the allowlist, so the row points at the passkey section of
  /Admin/Authentication.
- Requirement 4: `dev run` cannot see a refused request (that happens inside web-server after
  launch), so it follows the AiPreflight pattern. Before launch it prints one line: the public
  name, its passkey host and the proxy target when set; the one-line command when unset.
- Requirement 5 root cause, checked on twe-002 by a helper: `aspire run`'s "Trusting
  certificates..." trusts the one ASP.NET dev cert (FA9077E8…, which every dashboard and ingress
  port serves) in `~/.aspnet/dev-certs/trust` (OpenSSL). It adds the cert to an NSS database only
  when that database already exists (`UnixCertificateManager.GetNssDbs` checks `Directory.Exists`),
  and its check reports full trust when it finds none. Chromium on Linux reads only
  `~/.pki/nssdb`, which did not exist. No port served the 68:1B:A2:17… fingerprint; it was probably
  a stale tab. `dev run` now prints the exact `certutil` commands (create the db when it is
  missing, then import the PEM under dotnet's nickname with `P,,`). It runs on Linux only, skips
  when `DOTNET_DEV_CERTS_NSSDB_PATHS` is set, and says nothing when the cert is already in the db.
  It never edits the database itself.
- Version: `dev check-version` says source `2.0.0-beta.42` is one prerelease ahead of the last
  published `2.0.0-beta.41`, so this change ships in the unreleased beta.42 and needs no further
  bump.

## Spec corrections

- Requirement 4, "`dev run` prints the same one-line command when it sees a public-name request
  refused, or offers a dev command that sets the value". Changed to: before launch, `dev run`
  prints the one-line command when `Ingress:PublicUrl` is unset (the AiPreflight pattern), and
  the public name and proxy target when it is set. The dev CLI cannot see requests web-server
  refuses after launch. The goal (the operator sees the command from `dev run`) is unchanged.

## Results

`Ingress:PublicUrl` in the AppHost user secrets is now the one setting a public name in front of
`dev run` needs. In run mode the AppHost adds that URL's host to web-server's allowed passkey
hosts, and `localhost` stays allowed. A passkey ceremony on a host that is not allowed now returns
a typed "Host not allowed" problem. It still never echoes the host. The sign-in page shows
"Passkeys are not set up for <host>"; in Development it also prints the exact
`dotnet user-secrets set "Ingress:PublicUrl" "https://<host>" --id <AppHost id>` command, and
elsewhere it names no setting or id. web-server records refused hosts in memory, and Admin → Setup
shows a not-dismissable row naming them until a ceremony on that host is allowed (or the process
restarts with the new allowlist). The readme gains "Put a public name in front of `dev run`": the
setting, the pinned http port target, https at the proxy, the forwarded headers, a complete Caddy
block, and the same facts for nginx, IIS/ARR and tunnels. `tw-deploy` points to it. `dev run`
prints one line about the public name before launch. On Linux it also warns, with the exact
`certutil` commands, when the ASP.NET dev certificate is not in `~/.pki/nssdb`, the only database
Chromium browsers read, which Aspire's trust step skips when the folder does not exist.

### How to validate

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (after `dotnet run --file tools/dev-cli/dev.cs -- self-install`, since `tools/dev-cli/` changed).
- `./bin/dev check-version`: PASS (2.0.0-beta.42 is new; latest published is 2.0.0-beta.41).
- `./bin/dev lint-skills`: PASS (17 skills).
- `./bin/dev test` with the seven files below, one call: PASS, 8 passed, 0 failed.
  - `tests/container-apps/aspire/aspire-tests/public-url-passkey-host-model-tests.cs`: passed (3). Not a standalone runfile (aspire-tests project); dev test ran it by class.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-host-selection-tests.cs`: passed. Not a standalone runfile (project); dev test ran it by class.
  - `tests/tools/dev-cli-tests/public-url-preflight-tests.cs`: passed (Report_Given_ and FixCommands_Given_). Not a standalone runfile (project); dev test ran it by class.
  - `source/container-apps/web/features/settings/passkey-host-setup-row-tests.cs`: passed.
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs`: passed.
  - `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs`: passed.
  - `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs`: passed.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; --fix changed no files.

Fix pass 1 (review round 1 M1–M5), gates run on the fix tree:

- `dotnet run --file tools/dev-cli/dev.cs -- self-install`, then `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/public-url-preflight-tests.cs tests/container-apps/aspire/aspire-tests/public-url-passkey-host-model-tests.cs`: PASS, 3 classes passed, 0 failed.
  - `tests/tools/dev-cli-tests/public-url-preflight-tests.cs`: passed (Report_Given_, FixCommands_Given_). Not a standalone runfile (project); dev test ran it by class.
  - `tests/container-apps/aspire/aspire-tests/public-url-passkey-host-model-tests.cs`: passed (PublicUrlPasskeyHostModel_Given_, now with the IP-literal input). Not a standalone runfile (aspire-tests project); dev test ran it by class.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; --fix changed no files.

Fix pass 1 changes:

- M1: `dev run` lists AppHost user secrets only when `Ingress__PublicUrl` is unset. A failed list
  (non-zero exit) or a throw prints `PublicUrlPreflight.UnreadableSecretsReport`, a warning that the
  store was not read plus the setup command, and never "No public name".
- M2: with no current ASP.NET dev certificate, `dev run` prints `BrowserCertPreflight.NoCertificateLines`:
  the Chromium warning, `dotnet dev-certs https --trust`, and that the next `dev run` prints the
  certutil lines. It writes nothing.
- M3: `PublicUrlPreflight.PasskeyHost` and the AppHost's `PublicPasskeyHost` accept only a DNS host
  name (`UriHostNameType.Dns`), so an IP literal warns in the preflight and adds no `AllowedRpIds` entry.
- M4: the Chromium check is `certutil -d sql:~/.pki/nssdb -V -u V -n <nickname>`
  (`BrowserCertPreflight.VerifyArguments`), named in its Design region.
- M5: the checklist Design region describes the choice rows as dismissable and points at the
  passkey-host paragraph for the validation row.

Smoke for the fix pass: with `Ingress__PublicUrl` unset and the AppHost secrets store unreadable,
expect `dev run` to print "Warning: could not read the AppHost user secrets, so dev run cannot tell
whether Ingress:PublicUrl is set (…)" and the setup command. With
`Ingress:PublicUrl = https://203.0.113.10`, expect the "not an absolute URL with a public DNS host
name" warning and no passkey host on web-server. On Linux with no dev certificate, expect the
Chromium warning, `dotnet dev-certs https --trust`, and the next-run line.

Smoke:

1. With no `Ingress:PublicUrl`, run `dev run`. Expect a line "No public name. To put one in front
   of dev run (readme: Put a public name in front of `dev run`): dotnet user-secrets set
   "Ingress:PublicUrl" "https://<public host>" --id <AppHost id>". On Linux without the cert in
   `~/.pki/nssdb`, expect the yellow Chromium warning with the `certutil` commands. Run them,
   restart the browser, and expect `https://localhost:<dashboard port>/login` to load without
   ERR_CERT_AUTHORITY_INVALID.
2. Behind Caddy (`reverse_proxy localhost:63620`), open the public name and press Continue with
   passkey. Expect a message bar "Passkeys are not set up for <host>" that names `Ingress:PublicUrl`
   and the command with that host. Open `https://localhost:63610/Admin/Setup` and expect a row
   "This site was reached at <host>, which is not set up for passkeys, so nobody can sign in with
   a passkey there." with no "This is intended" button.
3. Run the printed command and restart `dev run`. Expect `dev run` to print "Public name:
   https://<host>. Passkeys are allowed at <host>. Point the proxy at http://localhost:63620 and
   forward X-Forwarded-Proto and X-Forwarded-Host." Expect passkey sign-in at the public name to
   work, and the Setup row to be gone.

### Review

Round 1, effort 3, roster general. Counts then: bug 2 open, suggestion 2 open, nit 1 open. The implementer record above covers build, check-version, lint-skills, the seven test files, and audit. That review did not re-run those gates.

Fix pass 1 addressed M1–M5. Its recorded gates are the build, the two test classes, and audit in the fix-pass list above.

Round 2, effort 2, roster general, re-reviewed that fix delta only. M1–M5 are fixed. No new findings. This review did not re-run build, test, or audit. One targeted command, `dotnet run --file /tmp/task-629-host-check.cs`, checked whether `Uri.HostNameType` still passed a host `Uri.CheckHostName` rejects. It did not.

Final counts: bug 2 fixed, suggestion 2 fixed, nit 1 fixed, open 0. Disposition: clean.

- Framework: `review/review-framework.md`
- Round 1: `review/round-1/general.md`, `review/round-1/merged.md`
- Round 2: `review/round-2/general.md`, `review/round-2/merged.md`
- Disposition: `review/disposition.md` (clean)

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 322499cc-2bf9-45de-9de6-8deb5b39e2fb, max-turns 500, Done — 2026-12-17T08:36:46Z
- Review oracle: Grok, effort 3, roster general, round 1, 2026-12-17. Open findings M1–M5.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28326-84ae-7fb1-9b86-1cd1537f312c, max-turns 200, artifacts general.md, merged.md — 2026-12-17T08:46:59Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3e8a1afd-4c3c-447d-9943-a774d6a329b9, max-turns 500, Done — 2026-12-17T08:53:38Z
- Review oracle: Grok, effort 2, roster general, round 2, 2026-12-17. Disposition clean; M1–M5 fixed.
- Installed ganda changed during this walk: was 12288 bytes f4aa354618020c29c185ed56e44b9e35888628b705cb0062c9bd09df98754ed8; now 12288 bytes 04b54f2e6a14d4f7706bfb571796989bade06930ad8d45a6534d73d5f676f07e

## Learnings

Misread: acceptance item 4 in `## Goal (implementer restatement)` drops the task's trigger "when it sees a public-name request refused". The task says `dev run` prints the one-line command when it sees that refusal, or offers a dev command that sets the value. The restatement keeps the command and the AiPreflight pattern, and `## Spec corrections` says the CLI prints before launch because it cannot see a refusal inside web-server. The review accepts that preflight as the offered command. It is not one of the open findings. The two `dev run` bugs are failure paths inside that preflight (a failed secrets list, and no current dev certificate), which the restatement does not mention.
