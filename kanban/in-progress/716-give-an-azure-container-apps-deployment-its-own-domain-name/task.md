# Give an Azure Container Apps deployment its own domain name

## Description

A deployed app answers only at the address Azure makes up,
`ingress.<environment default domain>`. The template can allow a custom domain for
passkeys (`passkey-rp-host`), but nothing binds the name or its certificate to the
container app. A binding made by hand is not in the published Bicep, so the next
`dev deploy` can remove it.

The first instance is live on `aca-neon` and needs its name before people join:
passkeys belong to the host they are made on, and Microsoft 365 redirect addresses
name it too.

## Propagation

required

## Decisions

- **One setting names the public host.** The operator sets it once, as an AppHost
  user secret or in the environment, and the release deploy job can set it as a
  variable. It binds the domain and allows the host for passkeys. Do not keep a
  second setting that must be given the same value.
- **Both Azure targets,** `aca` and `aca-neon`, on the app that is public: the
  ingress, or web-server without the yarp flag.
- **Without the setting nothing changes.** The published output stays the same.
- **The Azure address keeps working** and stays allowed for passkeys, so an
  administrator can still get in there during the move.
- **The certificate is Azure's free managed one.** No certificate file, no secret.
- **`dev deploy` leads the operator.** It says which DNS records are missing, with
  exact names and values, before it changes anything. Once the records are there,
  the same command finishes the job. Running it again later keeps the binding.

## Known facts

- `Aspire.Hosting.Azure.AppContainers` 17.0.2 has
  `ContainerApp.ConfigureCustomDomain(customDomain, certificateName)`. Its
  documentation describes several deployments: first with an empty certificate
  name, then the managed certificate, then with its name.
- `aca-neon` already configures the ingress in `PublishAsAzureContainerApp`
  (`ingress-resource.cs`).
- `Authentication:Entra:PublicOrigin` is a separate setting on purpose; its Design
  text in `ingress-resource.cs` says why. `dev deploy` may warn when it names
  another host than the custom domain.

Check in Microsoft's documentation before building, and record the source: the
records Azure asks for (`CNAME` and `asuid` `TXT`), when it checks them, how a
managed certificate is created and renewed, and what a DNS proxy such as
Cloudflare's does to that.

## Requirements

- A value that is not a bare DNS name refuses the deploy, as `passkey-rp-host` does.
- A deploy that stops halfway can be repeated.
- The smoke test asks the custom domain once it is bound, and the final line prints it.
- `dev open` opens the custom domain when there is one.
- `dev deprovision` says that the DNS records stay and should be removed.
- The guide explains the move of a live app to a new host: passkeys do not come
  along. When only existing accounts may use passkeys, an administrator opens
  sign-up for a moment, makes an account on the new host, gives it the
  Administrator role from the old address, closes sign-up and locks the old account.

## Checklist

- [x] One setting for the public host, bound on both Azure targets
- [x] DNS check with exact records, before anything changes
- [x] Managed certificate, created once and kept by later deploys
- [x] Passkey host, smoke, `dev open` and `dev deprovision` follow the setting
- [x] Release deploy job accepts it as an optional variable
- [x] `tw-deploy` guide: setup, the DNS records, and moving a live app
- [x] Tests on the published output with and without the setting, both targets, with and without yarp
- [x] Tests for the DNS check: missing, wrong, proxied and correct records

## Out of scope

- A deploy to a real subscription. Results give the commands an operator runs, and
  what each step should print.
- A root domain without a subdomain, and more than one custom domain.
- Creating DNS records for the operator.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-29), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
