## Session

2026-12-28 · Implementer, task 714. Dependency 713 is on this branch.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T13:13:08Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 131a63c1-4f60-4f3b-9321-a7c873610306, max-turns 200, artifacts verdict.json — 2026-12-28T13:19:09Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T13:34:05Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T13:56:27Z

## Goal (implementer restatement)

Reorganize the Authentication admin page and show only what applies

### Description

Admin, Authentication shows everything at once, in configuration terms, and
some of it does not apply to the site's current state. Steven, 2026-12-28: "it
just isn't very clear and not well organized. A lot on the screen", and "Maybe
some of the screen shouldn't even be visible until enabled."

### Propagation

required

### Depends on

- 713

### Problems seen

- The setup button, a note about saving, the registration tenant, the policy, the organization list, a paragraph of configuration keys, the passkey reminder and the passkey rules all have the same weight.
- "Bootstrap", "tenant", `Authentication:Entra:…` and similar terms are shown to the administrator.
- The passkey reminder sits in the Microsoft 365 section.
- Two entry boxes, one for a domain and one for an id, do nearly the same thing.
- A failed lookup shows its error twice: in the banner, and as plain text below the list, away from the box.
- Looking up the home organization shows nothing, because it is already listed.
- A looked-up organization is only added to the unsaved form, and nothing says so.
- An organization added by id never gets a name or a domain.

### Decisions

Microsoft 365 stays on this page, in its own section. It does not get a sub page.

| State | The Microsoft 365 section shows |
| --- | --- |
| Not set up | One line that says so, and the button to the setup guide |
| Set up, off | The on/off switch |
| On, specific organizations | The switch, whether new people can create an account, which organizations, and the list |
| On, any organization | The same, without the list |

- **Passkeys** are the second section: who can use them, and the reminder. The "Administrators only" choice appears only when Microsoft 365 is on. When it is the saved choice, it stays visible with the reason it cannot be combined with turning Microsoft 365 off.
- **Hidden is not deleted.** Turning Microsoft 365 off, or accepting any organization, keeps the stored list, and the page says it is kept.
- **One box** takes a domain or an id. It shows the organization it found, and the administrator then adds it. An organization already listed, the home one included, says so.
- **The list** shows the name and domain first and the id small. The home organization is marked and cannot be removed.
- **Name and domain for an id.** Microsoft Graph can give both (`findTenantInformationByTenantId`); check in Microsoft's documentation which permission it needs. The page must work without that permission: the row then says that the domain is unknown, and looking up the domain fills it in. Do not add a required permission or change a real registration.
- **Errors** for the box appear once, at the box.
- **Unsaved changes** are visible, and leaving the page with some asks first if the app already has a pattern for that.
- **Configuration keys and the registration details** move to the setup guide. Labels use plain words.

### One set of rules for the whole configuration

Steven, 2026-12-28: "unless this is enabled or this setting is certain setting,
these options don't make any sense, and we need that UX. To work that way. So we
don't confuse the admin."

This is a set of rules, not a state machine. Whether a configuration makes sense
depends only on its current values, never on the order in which they were set, so
there are no transitions to model.

Today the knowledge is in three places that do not know about each other:
`PasskeyAudienceRules.CanSave`, the conditions in
`authentication-setup-checklist-application.cs`, and conditions in the page.
Replace them with one function without side effects, in the identity library. It
takes the settings and what the deployment has set up, and returns for each
setting whether it applies, which choices are allowed and why not, plus the
problems of the whole. The page, the save check on the server, the setup
checklist and the agent actions all read it. None of them has its own condition.

#### What applies when

| Setting | Applies when |
| --- | --- |
| Offer Microsoft 365 | It is set up in the deployment |
| New people can create an account with Microsoft 365 | Microsoft 365 is on |
| Which organizations: specific or any | Microsoft 365 is on |
| Organization list | On, and specific organizations |
| Reminder to add a passkey | Microsoft 365 is on, because it appears only after such a sign-in |
| Passkeys for administrators only | Microsoft 365 is on, and at least one organization can sign in |
| Passkeys for anyone, or for existing accounts | Always |

#### Refused on save

- Passkeys for administrators only, while Microsoft 365 is not offered. This exists today.
- Passkeys for administrators only, while Microsoft 365 is offered but accepts no organization: specific organizations, an empty list, and no home organization. **Today this can be saved**, and then only administrators can sign in. `CanSave` looks only at whether Microsoft 365 is offered.

#### Allowed, but said plainly on the page

- Nobody new can join: passkey accounts are closed and Microsoft 365 creates none. This is right for a site whose accounts come from the directory sync (task 676).
- Anyone with a work account anywhere can create an account: any organization, and new people allowed.
- Microsoft 365 is on, but every sign-in is refused because no organization is accepted.

A stored configuration can also become invalid later, when the deployment loses
its client id. Reading it must then report the problem, not only saving it.

#### How to test it

The choices are few enough to test all combinations. For every combination,
assert that a configuration that can be saved leaves someone other than an
administrator a way to sign in, that a setting that does not apply never changes
who can sign in, and that the page shows exactly the settings that apply.

### Requirements

- Links from the setup checklist (`setup-offer-microsoft-365`, `setup-allow-bootstrap`, `setup-tenant-mode`, `setup-accepted-tenants`, `setup-passkey-audience`) still land on the setting. When it is hidden, they land on the control that reveals it.
- Apart from the one new refusal above, the server's behaviour does not change: permissions, the version check on save, and who may sign in.
- Hiding is presentation only. The agent actions and form prefill keep working for a hidden field, or say why it does not apply.
- Use the existing design system pieces and tokens, in light and dark, and on a narrow screen.

### Checklist

- One set of rules, read by the page, the save check, the checklist and the agent actions, tested over every combination
- Show each state of the table, with a test per state
- Test that turning Microsoft 365 off and on again keeps the list
- Test the box with a new domain, a known domain, the home domain, an id, and an unknown domain
- Test that each checklist link lands on a visible control in every state
- Move the configuration text to the setup guide and update the documentation that describes this page
- Record screenshots of each state in the results, with made-up organizations

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9

### Fix pass after round 1

- M1 — The HTTP save test now expects refusal with no accepted organization and success with Any.
- M2, M4 — Lookup offers missing details for home and other listed organizations. Normalization keeps known names and domains.
- M3 — Agent facts include displayName. The regression test reads the list back using the identity JSON reader.
- M5, M6 — Lookup errors describe both input types and use plain language. Removed unused label formatters and the duplicate listed-row decision.
- M7, M8 — The setup state has section and button spacing, loading uses the same heading, and only a stored list gets a retention notice in the configured editor.
- M9 — Updated the passkey guide and design notes for preview, optional Graph access, and stored names.
- Round 2: Blocked — open M10, M11, M12, M13
### Fix pass after round 2

- M10–M12. Check the unloaded page, inspect the signed-in prerender and update the OpenAPI expectation because the accepted organization record now carries a display name.
- M13. Dismiss a pending lookup when its organization is removed and cover that sequence in the draft tests.
- Round 3: Done
## Notes

- [Microsoft Graph documentation](https://learn.microsoft.com/en-us/graph/api/tenantrelationship-findtenantinformationbytenantid?view=graph-rest-1.0) lists CrossTenantInformation.ReadBasic.All for both application and delegated lookups. Only an existing grant is used. No registration or consent changes were made.
- The existing FormPrefillScope reports dirty edits to the shared navigation lock. Hidden values remain on the command.
- The default Aspire ports were already occupied. Stopped the local dev run attempt and used the repository's in-process Web.Server Playwright host on port 31714 with a virtual administrator passkey. Browser fixtures supply fictional settings without touching a real directory.

## Results

Admin → Authentication now shows Microsoft 365 setup, sign-in and organization controls only when they apply, with passkeys and their reminder together. One identity policy drives the editor, setup checklist, agent save and server validation. It prevents an administrators-only passkey policy when no Microsoft 365 organization can sign in and reports previously saved policies that lose that access. Administrators can preview a domain or ID, add the organization to the draft, and save. Optional Graph metadata improves labels without requiring new permissions. A lookup can fill in missing names and domains on listed organizations, including the home row. Agent saves retain those details.

### How to validate

- Smoke — Open Admin → Authentication before and after configuring Microsoft 365. Follow the five Setup anchors. Toggle sign-in and specific or any organizations, then look up a new organization, the home organization, a listed ID and an unknown domain. Add a result, try leaving, cancel or save, and reopen.
- Expect — Each link reaches a visible setting or its revealing control. Hidden settings keep their values. Lookup shows a preview or one local message. Add marks the draft unsaved and leaving prompts. Home cannot be removed. Choosing administrators only requires a working sign-in option for others.
- Playwright CLI — Confirmed that switching off hides Cedar Works and marks the form dirty, and switching on restores the list and clears the dirty indicator.
- Evidence — [specific organizations](evidence/authentication-page.png), [off](evidence/authentication-page-off.png), [any organization](evidence/authentication-page-any.png), [before setup](evidence/authentication-page-setup.png), [narrow dark view](evidence/authentication-page-narrow.png), [registration guide](evidence/admin-entra-provisioning.png). See the [evidence index](evidence/readme.md).
- Playwright CLI — [Preview](evidence/organization-preview.png) appeared before Add. After adding Rain Valley, an unknown domain produced [one inline error](evidence/organization-error.png). Navigating to Setup opened the Leave or Stay dialog.
- `./bin/dev build` passed with zero warnings and zero errors after the naming, test layout and subscription fixes.
- The following files ran together with `./bin/dev test`. Files without a standalone JARIBU_MULTI guard ran through the project runner. Four failures in the draft group revealed the missing state subscription. The corrected group passed all 15 tests on rerun.
- `./bin/dev test source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` passed (runfile).
- `./bin/dev test source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs` passed (runfile).
- `./bin/dev test source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` passed (runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed (project runner).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-tenant-lookup-tests.cs` passed (project runner).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed (project runner).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/checkbox-field-playwright-tests.cs` passed (project runner).
- `./bin/dev test tests/libraries/timewarp-identity-tests/passkey-audience-rules-tests.cs` passed (project runner).
- `ganda repo audit --fix` passed with 49 checks, zero failures and five warnings after shortening auth.md to the 500-line limit.


#### Round 1 fixes

- Playwright CLI — Captured [setup spacing](evidence/authentication-page-setup.png) and [home lookup](evidence/authentication-page-home.png) on the in-process Web.Server using fictional responses. After Add domain, Northwind Studio showed northwind.example once on the fixed row. Cedar Works remained the only removable row.
- `./bin/dev build` passed with zero warnings and zero errors after correcting four test identifiers flagged by TWA0023.
- Ran the six files together with `./bin/dev test`. The two source files are runfiles. The four integration files have no standalone guard and ran through their projects.
- `./bin/dev test source/container-apps/web/features/settings/entra-tenant-label-tests.cs` passed (1/1).
- `./bin/dev test source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs` passed (7/7).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs` passed (7/7).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/admin-authentication-page-tests.cs` passed (2/2).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed (17/17).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-tenant-lookup-tests.cs` passed (4/4) after rerunning this file alone with the assertion reading the post-action state.
- `ganda repo audit --fix` passed with 49 checks, zero failures and five warnings.

#### Round 2 fixes

- M10. The unloaded SPA test checks the Authentication section independently of its heading.
- M11. Inspected the signed-in server HTML. It contained Microsoft365Setup, OpenEntraGuide, PasskeyAccountSettings and AuthenticationSave. The deep-link test checks all four and rejects the sign-in fallback.
- M12. The OpenAPI description changed because the accepted organization record now carries a display name alongside the optional domain.
- M13 smoke — Look up cedar.example for a listed Cedar Works row with no domain. When Add domain appears, remove that row.
- Expect — The preview and row disappear together. The home organization remains and the form reports unsaved changes. Confirmed with [Playwright CLI on the in-process Web.Server](evidence/authentication-page-removed.png).
- `./bin/dev build` passed with zero warnings and zero errors.
- Ran the four files together with `./bin/dev test <files> --no-build --max-parallel 1`. All four use the project runner and have no standalone JARIBU_MULTI guard.
- `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs` passed 9/9.
- `tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs` passed 5/5.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs` passed 2/2.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed 18/18.
- `./bin/dev test --project web-spa-integration-tests,web-server-integration-tests --no-build --max-parallel 1` passed both projects in sequence. SPA passed 838/838 and server passed 786/786 with no skips.
- `ganda repo audit --fix` passed with 49 checks, zero failures and five warnings.

#### Review disposition

- Outcome: clean. Three rounds, effort 2, roster general (reviewer-claude, claude-opus-5-6).
- 13 findings raised, all fixed: 6 bugs, 3 suggestions, 4 nits. None open, none accepted as exceptions.
- Round 3 reviewed the round 2 fixes (a02a22ef0) and raised nothing new.
- Files: `review/review-framework.md`, and `merged.md` and `verdict.json` under each `review/round-N/`.
