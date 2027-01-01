# Lead The First Visit With Creating The Administrator And Name Accounts After The App

## Description

Two things on the sign-in and account pages are wrong for an app generated from the template. Both
were noticed when a generated app was deployed for the first time.

1. **First visit.** On a new site with no accounts, `/Login` leads with "Sign in with a passkey",
   which nobody can use yet. "Create account" is the small second choice, and nothing says that the
   first account becomes the administrator.
2. **Account name.** Every app calls its accounts "TimeWarp account". The text is the constant
   `PasskeyAccountName.Prefix`. It is the name a password manager shows for each passkey and the
   "Signed in" line in Settings. `agent-link-onboarding-prompt.cs` also says "my TimeWarp account".

## Requirements

### First visit

- While the site has no account, the card leads with the primary button "Create the administrator
  account" and one sentence that says the first account administers the site.
- As soon as an account exists the page is as it is today, for every passkey audience.
- The server decides whether the site has no account. The page learns only that yes or no, never a
  count.
- Two people who press the button at the same moment do not both become administrator. Check what the
  server does today and add a test if none covers it.
- Accounts stay free of personal data: no email, username or password is asked for.

### Account name

- The name comes from `BrandOptions.ProductName`, for example "Contoso account · <fingerprint>".
  This site keeps showing "TimeWarp account" if that is its product name; otherwise say what changes.
- The password manager entry and the line in Settings stay the same text, from one definition.
- Passkeys made earlier keep their old name, because a site cannot rename them. Settings shows the new
  name. Say so in the Design region that now explains the "TimeWarp user" case.
- The agent link prompt uses the same product name.

## Checklist

- [ ] First visit leads with the administrator account
- [ ] Sign-in page unchanged once an account exists
- [ ] Account name follows the product name in all three places
- [ ] Sign-in sample on `/DesignSystem` shows the first visit
- [ ] Tests for both states and for the name
- [ ] Screenshots of the first visit and the normal sign-in page, light and dark, and 390 pixels wide

## Propagation

required

## Session

- Created: from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058 (2027-01-01)
