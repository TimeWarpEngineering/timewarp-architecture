# Microsoft 365 sign-in

Open **Admin → Microsoft 365 sign-in** and copy the instructions. The site uses
the configured HTTPS `SiteMetadata:BaseUrl` for a move, then
`Authentication:Entra:PublicOrigin`. Supply the public origin if neither is set.
Keep a local administrator passkey available.

## Azure Container Apps with Neon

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

Use a unique `--name` for a second site. The registration name stays stable
when the address changes. Rerun with the new origin to keep old callbacks.
AppHost user secrets hold the four `Parameters:entra-*` settings and credential
metadata. Check for deployment environment overrides. Status checks the secret
reference, never the secret value. Use the printed expiry to plan renewal.
For local development, `dev entra setup` still uses Web.Server secrets and localhost.

For additional organizations, verify the registration supports any organization,
then confirm and save in **Admin → Authentication**. Link your Microsoft account
in **Settings**. Allow new Microsoft accounts explicitly if desired.

## Optional home directory sync

Include `--sync` on both setup commands to request Microsoft Graph
`User.Read.All` (application). A tenant administrator must review the printed
consent link and decide whether to grant organization-wide access. An agent
must never grant consent. In **Admin → Directory sync**, read people, review
proposed accounts and locks, and apply only the selected changes. Repeat when
membership changes. No scheduled read runs.

For release workflows, see [release deployment](release-deploy.md).
