# Passkey hosts on a deployed target

Not deployed: a public name in front of `dev run` is the AppHost user secret
`Ingress:PublicUrl`. In run mode the AppHost adds that URL's host beside `localhost`, and
`passkey-rp-host` is not read. The repository `readme.md` section "Put a public name in front of
`dev run`" is the operator's page for it.

Web-server's `WebAuthnOptions:AllowedRpIds` includes the public
ingress host. The C# default is `localhost`, which covers compose and a kind port-forward. Azure
Container Apps adds `ingress.<environment domain>` (the Container Apps environment's domain
output, not the ingress endpoint, so web-server and ingress do not cycle). An app without the yarp
flag has no ingress; on Azure Container Apps web-server is the public app and adds
`web-server.<environment domain>` instead. A custom domain is the
optional AppHost parameter `passkey-rp-host` (a bare DNS name, no scheme or port). Set it in
AppHost user secrets or `Parameters__passkey-rp-host`. `dev deploy` copies a user-secret value
into the aspire environment. It is emitted only when it is set and is not `localhost`. A custom
domain adds its own entry beside `localhost` and, on ACA, beside the ingress host. A value that
is not a bare DNS name refuses the deploy.

Passkeys work over the plain-http localhost URLs `dev open` prints: with `WebAuthnOptions:AllowedOrigins` empty,
web-server accepts `http` only when the origin host is loopback (`localhost`, `127.0.0.1`,
`[::1]`) and equals the selected RP ID — the same rule browsers use for a secure context. Any
other host needs https, or an explicit `AllowedOrigins` list (an exact match, no fallback).

## Give an Azure Container App a subdomain

For `aca` and `aca-neon`, the same parameter also binds HTTPS on the public app.
Use one subdomain such as `app.example.com`. Leave it unset for the initial deployment
so Azure assigns the public FQDN and verification ID. For a live app, start here.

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
   both records at your DNS provider to avoid a dangling alias.

See Microsoft's [managed certificate requirements](https://learn.microsoft.com/azure/container-apps/custom-domains-managed-certificates),
[hostname registration](https://learn.microsoft.com/cli/azure/containerapp/hostname) and
[certificate commands](https://learn.microsoft.com/cli/azure/containerapp/env/certificate).

## Move a live app

Passkeys stay with the host where they were created. Keep an administrator signed in at the
Azure address, which remains allowed. If only existing accounts can use passkeys, briefly open
sign-up, create an account and passkey on the new host, then grant that account the Administrator
role from the old address. Close sign-up, verify the new administrator can sign in and lock the
old account. For Microsoft 365, update the registered redirect addresses and set
`Authentication:Entra:PublicOrigin` separately.
