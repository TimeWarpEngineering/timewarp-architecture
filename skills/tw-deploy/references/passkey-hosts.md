# Passkey hosts on a deployed target

Not deployed: a public name in front of `dev run` is the AppHost user secret
`Ingress:PublicUrl`. In run mode the AppHost adds that URL's host beside `localhost`, and
`passkey-rp-host` is not read. The repository `readme.md` section "Put a public name in front of
`dev run`" is the operator's page for it.

Web-server uses `WebAuthnOptions:Sites` for explicit RP IDs and
`WebAuthnOptions:AllowedRpIds` for legacy hosts. The C# default is `localhost`, which covers compose and a kind port-forward. Azure
Container Apps adds `ingress.<environment domain>` (the Container Apps environment's domain
output, not the ingress endpoint, so web-server and ingress do not cycle). An app without the yarp
flag has no ingress; on Azure Container Apps web-server is the public app and adds
`web-server.<environment domain>` instead. A custom domain is the
optional AppHost parameter `passkey-rp-host` (a bare DNS name, no scheme or port). Set it in
AppHost user secrets or `Parameters__passkey-rp-host`. `dev deploy` copies a user-secret value
into the aspire environment. It is emitted only when it is set and is not `localhost`. Without
`passkey-rp-id`, a custom domain adds its own entry beside `localhost` and, on ACA,
beside the ingress host. With it, the custom domain selects the configured site. A value that
is not a bare DNS name refuses the deploy.

Passkeys work over the plain-http localhost URLs `dev open` prints: with `WebAuthnOptions:AllowedOrigins` empty,
web-server accepts `http` only when the origin host is loopback (`localhost`, `127.0.0.1`,
`[::1]`) and equals the selected RP ID — the same rule browsers use for a secure context. Any
other host needs https, or an explicit `AllowedOrigins` list (an exact match, no fallback).

## Give an Azure Container App a subdomain

For `aca` and `aca-neon`, the same parameter also binds HTTPS on the public app.
Use one subdomain such as `app.example.com`. Leave it unset for the initial deployment
so Azure assigns the public FQDN and verification ID. If users already have passkeys on that
address, follow [Move a live app](#move-a-live-app) before adding a subdomain.

```bash
dotnet user-secrets set 'Parameters:passkey-rp-host' app.example.com --project source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj
dev deploy --target aca-neon --no-browser
```

Substitute `aca` for Flexible Server. For a single shell command use
`env 'Parameters__passkey-rp-host=app.example.com' dev deploy --target aca-neon`.
Set the optional release variable `PASSKEY_RP_HOST` to the same name for automated deploys.
Keep it on every deployment so the generated Bicep retains the binding.

1. Read the exact values printed before confirmation. In your DNS provider add a CNAME
   for `app.example.com` pointing directly to the printed Azure FQDN and a TXT record at
   `asuid.app.example.com` containing the printed verification ID. If the provider appends
   `example.com`, enter just `app` and `asuid.app`. On Cloudflare select **DNS only**
   (grey cloud) and turn off CNAME flattening for this name.
2. Repeat the deploy command after propagation. It checks both records via Google Public DNS
   and stops before making changes if either fails. Azure validates ownership at hostname
   registration. The CLI then requests a free managed certificate with CNAME validation,
   waits for issuance and deploys the SNI binding. No certificate file or secret is needed.
   After interruption repeat the same command. It checks registration and certificate state
   before requesting anything. If issuance is `Failed` or `Canceled`, correct the validation
   problem in Azure or DNS, run the printed `az containerapp env certificate delete` command
   for that certificate, then repeat the deploy. Smoke checks the configured HTTPS host.
   `dev open --target aca-neon` uses the Azure address until Azure reports an SNI binding.
3. Keep the direct CNAME and TXT records in place. A proxy or intermediate CNAME can break
   issuance and automatic renewal. Keep public HTTP ingress accessible to DigiCert and, if
   the root has CAA records, allow `0 issue digicert.com`. After `dev deprovision`, remove
   both records for every custom host to avoid dangling aliases. Supply the same
   host and origins to deprovision so the reminders include every name.

See Microsoft's [managed certificate requirements](https://learn.microsoft.com/azure/container-apps/custom-domains-managed-certificates),
[hostname registration](https://learn.microsoft.com/cli/azure/containerapp/hostname) and
[certificate commands](https://learn.microsoft.com/cli/azure/containerapp/env/certificate).

## Choose the permanent RP ID before the first sign-up

Each passkey belongs to one relying party ID (RP ID). Changing that ID orphans
existing passkeys. With no new settings, each public host remains its own RP ID.
For a new service at `app.example.com`, set `Parameters:passkey-rp-host` to
`app.example.com` for routing and TLS and `Parameters:passkey-rp-id` to
`example.com` for passkeys. Only the configured app origin is accepted. Other
subdomains receive no permission. Choose a lowercase domain you control below
a public suffix. Avoid shared hosting domains.

Set these AppHost parameters via user secrets or environment on Azure Container
Apps, compose and Kubernetes. The app workflow reads `PASSKEY_RP_HOST`,
`PASSKEY_RP_ID` and `PASSKEY_ORIGINS`. For multiple parties configure web-server
`WebAuthnOptions:Sites` directly, one entry per RP ID with `Host`, `RpId` and a
comma-separated `Origins` string. Each host belongs to one party. Use exact HTTPS
origins including any non-default port, without a trailing slash. Omit Origins
only for a single host equal to or below its RP ID on the standard HTTPS port.
Leave those aliases out of the legacy AllowedRpIds list.

## Move a live app

Keep the original RP ID, account store and sign-in service. Configure DNS and
valid HTTPS for both addresses before switching traffic. On ACA, set up the CNAME and TXT records
above for every custom sign-in subdomain in `passkey-origins`. The CLI checks each name
and prepares a managed certificate for each. Bicep binds them all to the public
app. ACA deploys support custom subdomains only. Each must have a CNAME
pointing directly at the public app. This excludes root domains and sign-in
origins served by a separate front end from this ACA deployment path.
Keep `PASSKEY_RP_HOST`, `PASSKEY_RP_ID` and `PASSKEY_ORIGINS` set on every
release. Dropping the settings can change the RP ID or remove the old binding.
For Microsoft 365 update registered redirects and `Authentication:Entra:PublicOrigin`
separately.

If users signed up at the default Azure address, keep that exact address as
the RP ID and first origin. Azure already serves it over HTTPS. Only the new
custom host needs DNS records and a managed certificate. Keep the original app
and environment running. Substitute your actual FQDN below, including the
`web-server` prefix in an app without yarp.

```sh
old=ingress.environment.centralus.azurecontainerapps.io
env 'Parameters__passkey-rp-host=login.new-name.com' \
    "Parameters__passkey-rp-id=$old" \
    "Parameters__passkey-origins=https://$old,https://login.new-name.com" \
    dev deploy --target aca
```

For a move from `app.example.com` to `portal.example.com` with an existing parent
RP ID, use the following values. Both hosts can use this ID in every WebAuthn
browser. New registrations also use it.

```sh
env 'Parameters__passkey-rp-host=portal.example.com' \
    'Parameters__passkey-rp-id=example.com' \
    'Parameters__passkey-origins=https://app.example.com,https://portal.example.com' \
    dev deploy --target compose
```

If credentials were created for `app.example.com` itself, keep that exact ID
even for a sibling move. Use [Related Origin Requests](https://web.dev/articles/webauthn-related-origin-requests)
as for a completely different domain. For example, moving to `login.new-name.com`
uses these settings.

```sh
env 'Parameters__passkey-rp-host=login.new-name.com' \
    'Parameters__passkey-rp-id=app.example.com' \
    'Parameters__passkey-origins=https://app.example.com,https://login.new-name.com' \
    dev deploy --target aca-neon
```

Keep the old domain registered and serving both sign-in and
`https://app.example.com/.well-known/webauthn` for as long as these passkeys
are in use. The app serves the file at the RP ID host. If a marketing site
serves that host, publish this exact JSON there for the example above, with
HTTP 200 and Content-Type `application/json`. Keep it synchronized with Origins.
Outside the ACA deployment path, if a separate front end handles sign-in, it must publish the file itself at the
RP ID and forward each ceremony with the original public Host header. The
upstream must accept that name. The Azure FQDN selects the original RP ID
when it is itself the permanent ID. Substituting it for another public host
can select the wrong site.

```json
{"origins":["https://app.example.com","https://login.new-name.com"]}
```

For a parent RP ID the file belongs on the parent host. List the original
sign-in origin first. The app suggests the first listed address at or under
the RP ID if the browser refuses cross-domain use. Chrome and Edge support
related origins from 128, Safari from 18, and [Mozilla has implemented
support in Firefox](https://bugzilla.mozilla.org/show_bug.cgi?id=2010193).
Test the original passkey at both addresses before announcing the move.
