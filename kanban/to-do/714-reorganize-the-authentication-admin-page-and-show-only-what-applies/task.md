# Reorganize the Authentication admin page and show only what applies

## Description

Admin, Authentication shows everything at once, in configuration terms, and
some of it does not apply to the site's current state. Steven, 2026-12-28: "it
just isn't very clear and not well organized. A lot on the screen", and "Maybe
some of the screen shouldn't even be visible until enabled."

## Propagation

required

## Depends on

- 713

## Problems seen

- The setup button, a note about saving, the registration tenant, the policy,
  the organization list, a paragraph of configuration keys, the passkey reminder
  and the passkey rules all have the same weight.
- "Bootstrap", "tenant", `Authentication:Entra:…` and similar terms are shown to
  the administrator.
- The passkey reminder sits in the Microsoft 365 section.
- Two entry boxes, one for a domain and one for an id, do nearly the same thing.
- A failed lookup shows its error twice: in the banner, and as plain text below
  the list, away from the box.
- Looking up the home organization shows nothing, because it is already listed.
- A looked-up organization is only added to the unsaved form, and nothing says so.
- An organization added by id never gets a name or a domain.

## Decisions

Microsoft 365 stays on this page, in its own section. It does not get a sub page.

| State | The Microsoft 365 section shows |
| --- | --- |
| Not set up | One line that says so, and the button to the setup guide |
| Set up, off | The on/off switch |
| On, specific organizations | The switch, whether new people can create an account, which organizations, and the list |
| On, any organization | The same, without the list |

- **Passkeys** are the second section: who can use them, and the reminder. The
  "Administrators only" choice appears only when Microsoft 365 is on. When it is
  the saved choice, it stays visible with the reason it cannot be combined with
  turning Microsoft 365 off.
- **Hidden is not deleted.** Turning Microsoft 365 off, or accepting any
  organization, keeps the stored list, and the page says it is kept.
- **One box** takes a domain or an id. It shows the organization it found, and
  the administrator then adds it. An organization already listed, the home one
  included, says so.
- **The list** shows the name and domain first and the id small. The home
  organization is marked and cannot be removed.
- **Name and domain for an id.** Microsoft Graph can give both
  (`findTenantInformationByTenantId`); check in Microsoft's documentation which
  permission it needs. The page must work without that permission: the row then
  says that the domain is unknown, and looking up the domain fills it in. Do not
  add a required permission or change a real registration.
- **Errors** for the box appear once, at the box.
- **Unsaved changes** are visible, and leaving the page with some asks first if
  the app already has a pattern for that.
- **Configuration keys and the registration details** move to the setup guide.
  Labels use plain words.

## Requirements

- Links from the setup checklist (`setup-offer-microsoft-365`,
  `setup-allow-bootstrap`, `setup-tenant-mode`, `setup-accepted-tenants`,
  `setup-passkey-audience`) still land on the setting. When it is hidden, they
  land on the control that reveals it.
- The server's rules do not change: validation, permissions, the version check
  on save, and who may sign in.
- Hiding is presentation only. The agent actions and form prefill keep working
  for a hidden field, or say why it does not apply.
- Use the existing design system pieces and tokens, in light and dark, and on a
  narrow screen.

## Checklist

- [ ] Show each state of the table, with a test per state
- [ ] Test that turning Microsoft 365 off and on again keeps the list
- [ ] Test the box with a new domain, a known domain, the home domain, an id, and an unknown domain
- [ ] Test that each checklist link lands on a visible control in every state
- [ ] Move the configuration text to the setup guide and update the documentation that describes this page
- [ ] Record screenshots of each state in the results, with made-up organizations

## Session

Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
