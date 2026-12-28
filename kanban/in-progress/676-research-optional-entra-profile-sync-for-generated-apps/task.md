# Create and update accounts from the Microsoft 365 directory

## Description

An organization that signs in with Microsoft 365 wants its people in the app
before they first sign in, with their real names, and locked out when they
leave. Build that as an optional part of the template: a sync that reads the
people of the home organization and creates, updates, locks and unlocks their
accounts.

This was a research task until 2026-12-28. Steven then decided that the shared
part belongs in the template ("it's common enough … it probably should be in
architecture") and that this task builds it. It replaces RFC 219 Decision 5,
which left the sync to each product. Linking stays by tenant id and object id,
never by email.

## Propagation

required

## What belongs where

| Template | Product, such as CrunchIt |
| --- | --- |
| Reading the directory, preview, and applying it by hand | A different rule for who is included, if it needs one |
| Creating accounts, matching existing ones, locking and unlocking | Which roles people get |
| Name, email, job title, department, office | Its own staff data and pages |

## Decisions

- **By hand, always.** Steven, 2026-12-28: "a one-time start up and then a manual
  after that … We know when we have somebody onboard." There is no schedule, no
  background service, no timer and no work at startup. Nothing is read from
  Microsoft until an administrator asks for it.
- **Every run is the same two steps.** "Read people" shows a preview. "Apply"
  does what the preview shows, for the people who are ticked. Nothing changes
  before "Apply".
- **The preview** groups people: new, changed, to be locked, to be unlocked, and
  skipped with the reason. Each person can be unticked. Someone unticked under
  new or to be locked starts unticked the next time. So one new employee is:
  read, tick one person, apply.
- **Apply checks again.** If the directory or the accounts changed since the
  preview in a way that affects a ticked person, that person is not touched and
  the page says so.
- **Its own admin page.** It has a preview and a history, so it is not a section
  of the Authentication page. The page and its menu entry appear only when
  Microsoft 365 is set up and on. There is no on/off switch for the sync: without
  a click it does nothing.
- **Home organization only.** Other accepted organizations are not read.
- **Read everybody each time.** No change tracking. A read that cannot finish
  shows no preview.
- **Who is included by default:** enabled accounts that are not guests and have
  at least one licence. Free licences count too, because Microsoft's list does
  not tell them apart; the preview is where an administrator unticks such
  accounts. A product can replace this one rule in code.
- **Matching:** the tenant id and object id of the Microsoft 365 credential. An
  existing account with that credential is used, never duplicated. A merged
  account resolves to the surviving one.
- **Roles:** a new account gets what any new account gets. The sync never changes
  roles, and never makes the first administrator.
- **Names:** the Microsoft 365 name fills a display name nobody chose, which
  today is the text "Member". A name or email that the person set stays. Job
  title, department and office are read-only directory data.
- **Leaving:** a synced account that is disabled, deleted or no longer included
  is offered for locking, and "Apply" locks it with
  `AccountLockService.SetFromSyncAsync`. When it comes back, unlocking is offered
  only if the sync was the one that locked it. A lock set by an administrator is
  never offered for removal. The last administrator is never locked; the existing
  guard refuses that.
- **First-time account creation stays separate.** The sync works with
  `EntraAllowBootstrap` off, and synced people then sign in as known accounts.

## Microsoft Graph, from its documentation (read 2026-12-28)

- `GET /v1.0/users` with `$top=999` (the maximum; the default is 100), following
  `@odata.nextLink`.
- The least privileged application permission is `User.Read.All`. An
  administrator of the organization must consent to it.
- `accountEnabled`, `assignedLicenses`, `department` and `userType` come back only
  when named in `$select`. Select those with `id`, `displayName`, `mail`,
  `userPrincipalName`, `jobTitle` and `officeLocation`, and nothing else.
- The app signs in as itself: `client_credentials` with the scope
  `https://graph.microsoft.com/.default` at the home organization, using the app
  registration and secret that sign-in already has. Tokens last about an hour.
- Recently changed people can be missing for a short time. The page says so beside
  the people to be locked.
- Honour `Retry-After` on 429.

Sources: `learn.microsoft.com/graph/api/user-list`,
`learn.microsoft.com/graph/api/resources/user`,
`learn.microsoft.com/graph/auth-v2-service`.

## Requirements

- The setup guide and `dev entra setup` explain the permission and the consent,
  and offer the consent link. Nothing adds the permission to a registration, or
  consents, without the administrator doing it.
- Call Graph over HTTP, as `entra-provisioning.cs` does. Add no Graph SDK.
- Two administrators who apply at the same time do not create anyone twice. The
  variant without PostgreSQL still builds and passes its tests.
- The page says, in one sentence each, what is wrong and what to do when the
  permission is missing, the credential is refused, or Microsoft does not answer.
- A run is safe to repeat. A crash in the middle leaves accounts the next run
  completes.
- Tokens, secrets and people's data are not written to logs. The history keeps
  counts, times, and account ids.
- The page says that nothing happens by itself: someone who leaves keeps their
  account here until an administrator locks it or runs the sync.
- Reading and applying need the same permission as the site's authentication
  settings.
- A product can read the directory data of an account, and can tell synced
  accounts from others.

## Checklist

- [ ] Directory reader with paging, retry and the fields above
- [ ] Rule for who is included, with a seam for a product
- [ ] Preview with ticks that are remembered, and apply
- [ ] Create, match, update, lock and unlock
- [ ] History: who applied it, when, and what changed
- [ ] Remove any schedule, background service, brake, on/off switch and sync state machine from the work already on this branch
- [ ] Admin page and menu entry, in light and dark, and on a narrow screen
- [ ] Setup guide, `dev entra setup`, and the documentation for a product that uses it
- [ ] Tests with a fake Graph: several pages, a failure on the second page, 429, no consent, an expired secret, an existing account, a merged account, a person who changed their name, an administrator's lock, the last administrator, an unticked person, a change between preview and apply, two administrators at once
- [ ] Record screenshots of the preview, an applied run and each problem, with made-up people

## Out of scope

- A test against a real organization. Results say how to do it by hand; Steven
  does it when an organization has given consent.
- Groups, roles from Microsoft 365, photos, managers, and more than one
  organization.
- Generated names for accounts with no name: task 715.

## Session

- Turned from research into this build task: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
- Changed to runs by hand only, on Steven's request: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28)

## Resume note

2026-12-28

```text
Read `task.md` again: the decisions changed on 2026-12-28 while the first pass was running.

- The sync is by hand only: "Read people" shows a preview with ticks, "Apply" does it. Every run is the same.
- The branch holds the unfinished first pass in one `wip` commit. Keep what still fits (the Graph reader, matching, locking, setup guide, `dev entra setup`). Remove the schedule, the background service, the brake, the on/off switch, the sync states, and the settings and columns only they needed.
- The migration `AddDirectorySync` was never released. Delete it and generate one migration for the final model, instead of adding a second one.
- The screenshots under `evidence/` show the first pass. Delete them and record new ones of the final pages.
- `work.md` says the first pass was never built or tested as a whole. That was a guess: it was at least run for those screenshots. Correct the line.
```
