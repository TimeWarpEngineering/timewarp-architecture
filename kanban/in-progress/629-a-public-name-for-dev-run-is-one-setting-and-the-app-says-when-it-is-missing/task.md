# A public name for dev run is one setting, and the app says when it is missing

## Description

Putting a public name in front of `dev run` (a reverse proxy such as Caddy in front of the
Aspire YARP ingress, as `arch.timewarp.work` runs today) takes two user secrets in two
stores, and nothing a new template user sees says so:

- AppHost store: `Ingress:PublicUrl` = `https://<host>`
- web-server store: `WebAuthnOptions:AllowedRpIds:0` = `<host>`

A fresh app needs neither at `localhost`. Both matter only when the public name goes in
front. Today that case is written down only in code comments in `ingress-resource.cs`, and
the passkey half only for deployed targets in `skills/tw-deploy/references/passkey-hosts.md`.
Crunchit hit this on 2026-12-16: the two settings were found by reading the arch instance's
secret stores.

The admin cannot learn it from the site at the public name, because passkey sign-in fails
there until the host is allowed. They can reach Admin → Setup from `localhost`.

Propagation: required

## Requirements

1. **One setting.** In run mode, when `Ingress:PublicUrl` is set, the AppHost passes its host
   to web-server as an allowed passkey host, the way the Azure Container Apps path already
   adds the ingress host. `localhost` stays allowed. Setting `Ingress:PublicUrl` alone makes
   passkeys work at the public name. First check whether the existing `passkey-rp-host`
   AppHost parameter already reaches web-server in run mode; if it does, derive it from
   `Ingress:PublicUrl` when it is unset, and do not add a second path.
2. **The failure explains itself.** When a passkey ceremony is asked for on a request host
   that is not an allowed passkey host, the sign-in page says which host was used and that
   it is not set up for passkeys. In Development it also names the setting and prints the
   exact `dotnet user-secrets set "Ingress:PublicUrl" "https://<that host>" --id <AppHost id>`
   command. Outside Development it does not print setting names or ids.
3. **A Setup checklist row.** Admin → Setup shows a row that is not dismissable while the
   site has been reached at a host that is not an allowed passkey host, and names that host.
   The row clears when the host is allowed. Use the existing catalog in
   `authentication-setup-checklist-application.cs`; its design region already covers
   not-dismissable validation rows.
4. **Docs and the dev CLI.** The readme gets a short section "Put a public name in front of
   `dev run`": the one setting, the proxy target (the pinned ingress http port), and that the
   proxy must send `X-Forwarded-Proto` and `X-Forwarded-Host`. `dev run` prints the same
   one-line command when it sees a public-name request refused, or offers a dev command that
   sets the value, following the pattern `ai-preflight.cs` uses for the AI key.
   The section is written so a person or their agent can do it without reading code. It
   carries a complete Caddy example (the `host` matcher plus `reverse_proxy localhost:<pinned
   http port>` block that arch and crunchit use on twe-002), says which values to swap, and
   says the same three facts hold for any other proxy (nginx, IIS/ARR on Windows, a cloud
   tunnel): target the pinned ingress http port, terminate https at the proxy, forward
   `X-Forwarded-Proto` and `X-Forwarded-Host`. The `tw-deploy` skill links to it.
5. **The local dashboard opens without a certificate warning.** `dev run` prints "Trusting
   certificates", yet on twe-002 (Linux, Brave) `https://localhost:<dashboard port>/login`
   shows NET::ERR_CERT_AUTHORITY_INVALID. The dashboard served a `CN=localhost` certificate
   (SHA-1 68:1B:A2:17…) that is not the one `dotnet dev-certs https --check --trust` reports
   as trusted (FA9077E8…), and the user had no `~/.pki/nssdb`, which Chromium browsers read
   on Linux. Find which certificate the dashboard uses and why the trust step does not cover
   it, then make `dev run` either trust it for Chromium browsers or say exactly what to run.
6. Tests: a run-mode AppHost test that `Ingress:PublicUrl` yields the passkey host on
   web-server; an integration test for the sign-in message on a host that is not allowed;
   a checklist test for the new row appearing and clearing.

## Checklist

- [x] `Ingress:PublicUrl` alone allows passkeys at that host in run mode
- [x] Sign-in page names the host that is not allowed; Development also prints the command
- [x] Setup checklist row appears for a host that is not allowed, and clears
- [x] Readme section and `dev` output or command
- [x] Caddy example and the any-proxy facts in the readme section
- [x] Dashboard opens in a Chromium browser on Linux without a certificate warning, or `dev run` says what to run
- [x] Tests for the three behaviours
- [x] Version bump

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-17)

## Notes

- Asked for by Steven on 2026-12-17 after the Crunchit regeneration (crunchit task 060).
- Related: 622 (generated apps get their own UserSecretsId values). The command in
  requirement 2 must print the generated app's own AppHost id.
- The checklist's six rows today are all about who can sign in; none is about hosts.
- The site must learn "reached at host X" from requests. Decide where that is kept (memory
  for the process lifetime is enough; nothing here needs a table).
