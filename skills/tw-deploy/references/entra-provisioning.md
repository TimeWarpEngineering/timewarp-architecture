# Microsoft 365 sign-in

Open **Admin → Microsoft 365 sign-in** and copy the instructions. The site uses
the configured HTTPS `SiteMetadata:BaseUrl` for a move, then
`Authentication:Entra:PublicOrigin`. For deployed sites, supply the public origin if neither is set.
Keep a local administrator passkey available.

## Local development

Run `dev entra setup --public-origin https://app.example --tenant <guid> --dry-run`
with the local HTTPS name. Show the plan and wait for approval, then repeat
without `--dry-run`. Restart with `dev run` and check `dev entra status`.
For direct localhost, omit `--public-origin`. Local setup uses Web.Server secrets and includes localhost callbacks.

## Azure Container Apps

Use the published target throughout. The example uses `aca-neon`. For Azure
Database for PostgreSQL use `aca` in all four commands.

Have the operator run `az login` for the home tenant. From the generated app,
substitute its HTTPS origin and tenant GUID. Choose `home` for this organization
or `any` for work accounts from other organizations.

```sh
dev entra setup --target aca-neon --tenant <guid> --public-origin https://app.example --audience home
```

Show the plan and wait for approval. Only after approval run the same command
with `--yes`, deploy and check the active Web.Server revisions.

```sh
dev entra setup --target aca-neon --tenant <guid> --public-origin https://app.example --audience home --yes
dev deploy --target aca-neon --yes
dev entra status --target aca-neon
```

For repair or a move, omit `--audience` to preserve the registration's audience.
One AppHost user secrets store holds one site. Applying a second site with a
unique `--name` replaces all four parameters. Use separate stores to keep both. The registration name stays stable
when the address changes. Rerun with the new origin to keep old callbacks.
AppHost user secrets hold the four `Parameters:entra-*` settings and credential
metadata. Check for deployment environment overrides. Status checks the secret
reference, never the secret value. Before expiry, add `--new-secret` to both
setup commands to append a credential. Deploy and verify sign-in before an
administrator retires the previous credential.
Setup reuses a manually configured client ID and secret. Check the listed
credential names and expiry dates before retiring any old credentials.

For additional organizations, verify the registration supports any organization,
then confirm and save in **Admin → Authentication**. Link your Microsoft account
in **Settings**. Allow new Microsoft accounts explicitly if desired.

## Optional home directory sync

Include `--sync` on both setup commands to request Microsoft Graph
`User.Read.All` (application). A tenant administrator must review the printed
API permissions page in the Entra admin center and decide whether to grant
organization-wide access. The printed Azure CLI alternative is also for that
administrator. An agent
must never grant consent. In **Admin → Directory sync**, read people, review
proposed accounts and locks, and apply only the selected changes. Repeat when
membership changes. No scheduled read runs.

For release workflows, see [release deployment](release-deploy.md).

why: task 723 resume, 2026-12-30, distinguish local and published setup and administrator consent.
