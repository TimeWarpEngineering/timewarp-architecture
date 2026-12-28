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
| Reading the directory, preview, schedule, "Sync now" | A different rule for who is included, if it needs one |
| Creating accounts, matching existing ones, locking and unlocking | Which roles people get |
| Name, email, job title, department, office | Its own staff data and pages |

## Decisions

- **Off by default.** It can be turned on only when Microsoft 365 sign-in is set
  up and on. An app that does not use it behaves as before.
- **Its own admin page.** It has a preview, a status and a history, so it is not
  a section of the Authentication page. The page and its menu entry appear only
  when Microsoft 365 is on.
- **Home organization only.** Other accepted organizations are not synced.
- **Read everybody each time.** No change tracking. A run reads every page, then
  compares. A run that cannot read to the end changes nothing.
- **Who is included by default:** enabled accounts that are not guests and have
  at least one licence. Free licences count too, because Microsoft's list does
  not tell them apart; the preview is where an administrator sees and removes
  such accounts. A product can replace this one rule in code.
- **The first run is by hand.** It shows who would be created, matched and
  skipped, with the reason, and creates nobody until the administrator confirms.
  A person left out there stays out until an administrator includes them.
- **After that it runs by itself** every hour, and on "Sync now".
- **Matching:** the tenant id and object id of the Microsoft 365 credential. An
  existing account with that credential is used, never duplicated. A merged
  account resolves to the surviving one.
- **Roles:** a new account gets what any new account gets. The sync never changes
  roles, and never makes the first administrator.
- **Names:** the Microsoft 365 name fills a display name nobody chose, which
  today is the text "Member". A name or email that the person set stays. Job
  title, department and office are read-only directory data.
- **Leaving:** an account that is disabled, deleted or no longer included is
  locked with `AccountLockService.SetFromSyncAsync`. When it comes back, the sync
  unlocks it only if the sync was the one that locked it. A lock set by an
  administrator is never removed by the sync.
- **Brake.** A run that would lock more than five accounts and more than a tenth
  of the synced ones locks nobody, says so on the page, and waits for an
  administrator to confirm. The last administrator is never locked; the existing
  guard refuses that.
- **First-time account creation stays separate.** The sync works with
  `EntraAllowBootstrap` off, and synced people then sign in as known accounts.

## The sync has real states

Off; waiting for permission; ready for the first run; on; stopped and needs
attention (permission withdrawn, credential expired, brake). Model them as states
with the allowed moves between them, as the repo does elsewhere, not as a set of
flags. The page shows one sentence per state, and the action that leads out of it.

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
- Recently changed people can be missing for a short time. That is one more
  reason for the brake.
- Honour `Retry-After` on 429.

Sources: `learn.microsoft.com/graph/api/user-list`,
`learn.microsoft.com/graph/api/resources/user`,
`learn.microsoft.com/graph/auth-v2-service`.

## Requirements

- The setup guide and `dev entra setup` explain the permission and the consent,
  and offer the consent link. Nothing adds the permission to a registration, or
  consents, without the administrator doing it.
- Call Graph over HTTP, as `entra-provisioning.cs` does. Add no Graph SDK.
- One run at a time across all copies of the app, on PostgreSQL. The variant
  without PostgreSQL still builds and passes its tests.
- A run is safe to repeat. A crash in the middle leaves accounts the next run
  completes.
- Tokens, secrets and people's data are not written to logs. The history keeps
  counts, times, and account ids.
- Turning the sync off stops it and deletes nothing. The page says that people
  who leave are then no longer locked.
- Starting a sync, confirming it and changing it need the same permission as
  the site's authentication settings.
- A product can read the directory data of an account, and can tell synced
  accounts from others.

## Checklist

- [ ] Directory reader with paging, retry and the fields above
- [ ] Rule for who is included, with a seam for a product
- [ ] Preview, confirm, and accounts left out
- [ ] Create, match, update, lock, unlock, brake
- [ ] States, schedule, one run at a time, history
- [ ] Admin page and menu entry, in light and dark, and on a narrow screen
- [ ] Setup guide, `dev entra setup`, and the documentation for a product that uses it
- [ ] Tests with a fake Graph: several pages, a failure on the second page, 429, no consent, an expired secret, an existing account, a merged account, a person who changed their name, an administrator's lock, the last administrator, the brake
- [ ] Record screenshots of each state with made-up people

## Out of scope

- A test against a real organization. Results say how to do it by hand; Steven
  does it when an organization has given consent.
- Groups, roles from Microsoft 365, photos, managers, and more than one
  organization.
- Generated names for accounts with no name: task 715.

## Session

- Turned from research into this build task: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
