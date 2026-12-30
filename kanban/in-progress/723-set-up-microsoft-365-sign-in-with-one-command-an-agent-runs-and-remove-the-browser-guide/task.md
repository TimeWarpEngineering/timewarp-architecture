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

## Resume note

2026-12-30

```text
The command and the removal are good. Keep them. Fix these before review.

1. The copied instructions must fit the running app. `GetSiteSettings.Handler` hard-codes `--target aca-neon` in every text.
   - An app that runs in Development gets the local commands: `dev entra setup` without `--target` (with its configured public origin and tenant), its dry run first, then a restart and `dev entra status`. An app served locally behind its own HTTPS name is the first place this page is used.
   - A deployed app gets the target it was deployed with. Let the AppHost pass its publish target to web-server and read it from configuration. When it is not known, the text tells the agent to ask.
   - `--target aca` works like `aca-neon`: both have the same `web-server` container app. Other targets are refused with a message that says so, and the page then says what to do instead of showing a command that is refused.
   - Move the text out of the settings handler into a type of its own, with tests for: local, deployed first setup, change of address, repair, origin unknown.

2. Directory sync. In the first live use, **Read people** failed with "Graph permission is missing" and nothing said how to add it.
   - The text says: ask me whether I want directory sync, and if yes add `--sync` to both setup commands.
   - Where Directory sync shows that error, link to the page with the instructions.
   - The printed consent link goes to `/adminconsent` without a redirect, which returns the administrator to the app's `/signin-oidc` and an error page. Print the registration's API permissions page in the Entra admin center instead, and the `az ad app permission admin-consent --id <client id>` command as the other way. A person does either one; the agent does not run it. Give the page's own consent link the same check.

3. A site that was set up by hand has a stored client id and secret but no `EntraSetup:*` values. The first run on it must reuse that registration and leave a working site. Name in the plan every other credential on the registration, with its end date, so a person can remove an old one. Never delete a credential this command did not make. Add a test.

4. The page. `Copy instructions for your agent` is stretched over the whole card; give it its natural width like the other buttons. Show the copied text in one code block that keeps its line breaks and scrolls or wraps on a narrow screen, not as spaced paragraphs, so that the commands are recognizable. Copied and shown text stay identical.

5. Evidence gate: all 7 changed UI files are uncovered, because no line in `evidence/readme.md` has a `covers` clause. Add them, for example `covers MicrosoftSetupPage` on an `/admin/microsoft-365` line, `covers AuthenticationPage`, `covers SetupPage`, `covers SettingsPage`, `covers page-registry-tests`. A clause may name only UI files this branch changed; one other name voids the clause. Take the page screenshots again after items 1 to 4, light and dark, plus one at 390 pixels wide, and check them yourself.
```
