# Set up Microsoft 365 sign-in with one command an agent runs, and remove the browser guide

## Description

Setting up Microsoft 365 sign-in for a deployed app should be: an administrator copies one text
from `/admin/microsoft-365`, gives it to their agent, reads the planned changes and says yes.

Today the page explains the work instead of doing it. The browser guide from 666 and 667 can only
start after somebody has made and configured a second registration by hand. The command
(`dev entra setup`) handles local development only: it always adds localhost callbacks, writes the
settings to the Web.Server user secrets, and never touches the AppHost parameters a deploy reads.

On 2026-12-30 the sign-in of a deployed app was set up with a few `az` calls and one deploy:

1. Create a registration for that site, with `{origin}/signin-oidc` as its only callback.
2. Create its service principal.
3. Add a client secret and pipe it into the AppHost user secrets. Nothing prints it.
4. Store the client id, tenant id and public origin as AppHost parameters.
5. `dev deploy`.

Steven, about the page: "We want this to be all agent instructions... Can we make this easier
somehow in the timewarp-architecture template?" He approved this replacement and the removal of
the browser guide.

## Propagation

required

## Requirements

### One command for a deployed site

- `dev entra setup` gets a deployed mode, for example `--target aca-neon --public-origin https://…`.
  Pick the option names that fit `dev deploy`. Local setup stays the default and keeps working.
- It works on its own registration, named for the app and separate from the development one, with
  only that site's callback. It never adds localhost callbacks to it and never changes the
  Web.Server user secrets.
- It finds or creates the registration and its service principal, adds a secret only when one is
  needed, and stores `entra-client-id`, `entra-tenant-id`, `entra-public-origin` and
  `entra-client-secret` where `dev deploy` reads them.
- The secret is never printed, logged, or put on a command line. Pass it through standard input,
  also to `dotnet user-secrets`. Name the credential and print its end date.
- New registrations accept the home organization only or any organization, as the operator chooses.
  The plan says which. An existing registration's audience changes only with approval.
- Running it again changes nothing. With a new `--public-origin` it adds the new callback, keeps
  the old one, and updates the stored origin, so a move to another address is the same command.
- Optional: add the directory sync permission (`User.Read.All`, application). Consent is a grant
  over the whole organization, so a person gives it: print the exact consent link and stop there.

### Safe for an agent to run

- Without `--yes` it reads, prints the complete plan (tenant, registration, callback, audience,
  permission, credential, stored settings) and changes nothing. With `--yes` it applies that plan.
  It never waits for typed input when its input is not a terminal.
- It refuses, with the command that fixes it, when `az` is missing or signed in to another tenant,
  when the account may not create registrations, and when several registrations match.
- Interrupted halfway, a second run continues. It never leaves a second registration or a pile of
  unused credentials.
- A check command, for example `dev entra status --target aca-neon`, compares the registration, the
  stored settings and the running site, and names each difference. It needs no write permission.

### The page

- `/admin/microsoft-365` shows the current settings, as now, in one card: sign-in address, home
  organization, accepted organizations, and whether sign-in works or what is missing.
- A second card has one button, **Copy instructions for your agent**, and shows the text it copies.
  Reuse the copy action of the Agent links page.
- The server writes the text for this instance: its public origin, whether it is a first setup, a
  change of address or a repair, the exact commands in order, which command shows the plan, that
  the agent shows the plan and waits for a yes before `--yes`, the deploy, and the check at the
  end. It holds no secret. It says what only a person can do: `az login`, and the consent link.
- The origin comes from trusted configuration, never from the request's host header. When it is not
  configured, the text tells the agent to ask for it.
- After setup, tell the administrator what comes next: link their own Microsoft account in
  Settings, and that new people still cannot create an account unless they allow it.
- When another organization is accepted but the confirmation on Authentication is still off, say so
  here, on the Setup checklist and on the link screen, with a link to that checkbox. Today a person
  gets a bare Microsoft error (AADSTS50020).

### Remove

- The browser guide and what only it uses: the discover, plan, apply and cancel steps, the
  provisioning client and its settings, the journal and the managed configuration that overrides
  deployment settings, their endpoints, contracts, tests and guides. `/admin/entra-provisioning`
  may go too.
- Before removing the override, check that no running app depends on it. An app started with a
  leftover journal ignores it, starts normally and logs one line saying the file can be deleted.
  Never delete it for the operator. `EntraProvisioning:*` settings that remain get the same line.
- Move 669, 673 and 677 to done with a short note that this task removed the guide they served, or
  to wherever this board keeps tasks that are no longer needed. Reduce 675 to what is still true
  after this change, or close it the same way.
- `skills/tw-deploy/references/entra-provisioning.md` becomes the short reference for the command.
  Remove `documentation/developer/guides/entra-provisioning.md` if nothing in it is left.

## Checklist

- [x] Deployed mode, plan without `--yes`, apply, rerun, change of address, and check command
- [x] Tests for each refusal, for an interrupted run, and that no output or argument holds the secret
- [x] The page with status and copied instructions; the text tested for first setup, change of
      address and repair
- [x] Missing confirmation shown on the three pages
- [x] Browser guide removed, with its settings, endpoints, tests and documents
- [x] A leftover journal does not stop or change an app
- [x] Follow-up tasks 669, 673, 675 and 677 settled
- [x] Screenshots of the page: not configured, working, and something missing, light and dark

## Out of scope

- Live changes to any Microsoft tenant. Use the existing deterministic Graph and `az` fixtures.
- Release-workflow deploys. Their repository variables stay documented in `release-deploy.md`.
- Cutting a release.
