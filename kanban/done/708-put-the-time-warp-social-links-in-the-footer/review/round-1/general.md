# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 66f29c96a83da71d37b4323aa0ce0b1f4dbe955e..b0b64cd5cea685c8afbb18a9021050a11d60e691
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation. Signed-out visitors never see the footer links. Trigger (produced): any anonymous page view. The handler takes AuthenticationStateProvider and passes it to the base. ApiHandler.RequiresAuthentication is true when that provider is not null and the request is an IQuery, so Handle returns ApiOutcome.Skipped for a signed-out user before any request is sent. The provider is registered in both the WASM and the server host, so dependency injection always supplies it. Impact: the public read exists for these visitors, but the SPA never calls it for them. The recorded validation checked the anonymous case only with a direct GET, and every screenshot is an administrator. Fix: do not take or pass the AuthenticationStateProvider in this handler, as LoadAssistantIdentity does. Recurrence: add a SPA state test that sends FetchFooterLinks with an anonymous principal and expects PublishedFooterLinks to be filled. An analyzer could also flag an ApiHandler that passes the provider for an [EndpointAllowAnonymous] query.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation. The public links live in SiteSettingsState, whose Initialize() empties them, and that runs during normal anonymous startup. Trigger (produced, visible once M1 is fixed): AuthenticationStateListener.ApplyPrincipalAsync calls ClearSiteSettings for every signed-out principal, and ClearSiteSettings calls Initialize(). This races with the fetch in TimeWarpPage. If the fetch finishes first, the icons vanish until another page mounts. SessionStore.Reset() on a principal change and the ResetStore action also empty the list, and nothing reloads it on the current page. The assistant identity has a reload for both cases. Fix: do not let the sign-out clear touch the public list. Either have ClearSiteSettings reset only the protected snapshot, or keep the links in a state that is not tied to the session. Load them where LoadAssistantIdentity is loaded: in the listener after the identity work, again when the principal changed, and after ResetStore. Recurrence: a state test that fetches the links, sends ClearSiteSettings and expects them to remain, plus one for ResetStore.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:232

Violation. A decorative footer read can raise an error on any page and holds up the shell. Trigger (produced): a dropped connection or a 5xx while any page mounts. FetchFooterLinks derives from DefaultApiHandler, which publishes ProblemDetailsNotification, so the shell shows an error bar about something the person did not ask for. The Design region of LoadAssistantIdentity states the rule for this kind of read: a failure must not toast on pages that never asked for it. The call is also awaited before LoadShellNav and the drawer close, so a slow response delays both, and a thrown request skips them. TimeWarpPage mounts with each page, so the request and its database read repeat on every navigation, not once per app load. Fix: use an ApiHandler whose HandleError keeps the current list silently, and move the load out of TimeWarpPage.OnAfterRenderAsync into the once-per-app load described in M2. Recurrence: a state test where the read returns a 500 and no notification is added.

### M4 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:468

Opportunity. On a phone the version drops to a row of its own. Trigger (produced): time-warp-page.png and time-warp-page-dark.png at 360px with five links. The footer has three rows, and 2.0.0.0 sits alone at an odd indent on the third row, because its button is wider than its text and wraps to the left. The task asks to keep the version as it is, and the footer takes about 110 of 800 pixels. Fix: below 880px, give the icon group its own full-width row and keep the version at the right end of the first row, or make the version button only as wide as its text and push it to the right. Check with six links. Recurrence: extend the narrow-shell layout test to run with published links and assert that the version shares a row and is right aligned.

### M5 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-identity/settings/footer-link.cs:13

Opportunity. The icon is a free string and its legal values are kept in two places. FooterLink.Icons lists the names, and the @switch in TimeWarpPage.razor repeats them with a default branch. Trigger (produced): someone adds a name to Icons and not to the switch. The save is accepted and the footer silently shows the plain link icon. AGENTS.md says that when two things must agree, one is generated from the other or a build check is added. The string also hides the legal values from the OpenAPI, CLI and MCP callers of footer-links.update. Fix: make Icon a closed enum (GitHub, X, Discord, LinkedIn, YouTube, Email, Link) stored by name, build the select items from it, and render from one exhaustive switch expression. Recurrence: the enum rejects unknown icons, and a missing case fails the build.

### M6 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity. A refused save does not say which link is wrong or why. Trigger (produced): an administrator with up to 12 rows types hello@example.org without mailto:, or leaves one name blank. One rule covers the whole list, so every failure returns the same sentence, 'Use a name, a listed icon and a blank, HTTPS or mailto address for each footer link.' The same sentence is returned for too many links and for text that is too long, where it is misleading. The page does no checking of its own. Fix: use RuleForEach with a separate rule and message for name, address and icon, a separate rule for the list size, and include the row number or the link name in each message. Recurrence: have the validation test assert the message for each refused input, not only IsValid false.

### M7 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:1

Opportunity. The controls in an editor row do not line up on desktop. Trigger (produced): footer-links-page.png and footer-links-page-dark.png at 1440px. The Icon label sits about 2px above the Name and Address labels, the select ends about 1px above the text inputs, and the Up, Down and Remove buttons sit about 2px below the inputs. It repeats on every row. Fix: give the label and control rows a shared grid so all controls share one line, or use the FormGrid and FormField components that AuthenticationPage uses. Recurrence: using the shared form components keeps rows aligned without page-specific CSS.

### M8 — Severity: nit — Status: open

- Location: source/libraries/timewarp-identity/settings/site-settings.cs:18

Opportunity. The Design regions that describe these types were not updated. site-settings.cs still says the host maps both lists as jsonb, although there are now three, and does not describe FooterLinks or why it has its own setter. The entity configuration's Design region explains the default of its settings columns but not this one, whose default comes from FooterLink.Placeholders() so existing rows get the six entries. site-settings-state.cs and TimeWarpPage.razor do not mention the public links. Trigger (produced): the next reader looks in these regions for intent and finds a count that is wrong. Fix: add one or two sentences to each region, including the load rule chosen for M2 and M3. Recurrence: none beyond review, since code cannot check this prose.

## Reviewer notes

I compared the restated goal with the task; they match, so no misread was recorded. I read the product diff (apart from the generated migration designer file) and followed the change through the settings entity, EF mapping, migration, store snapshot and update paths, both contracts and handlers, the SPA state, the shell, the admin page, the new tests and the recorded results.

Server side: sound. The list is copied in Snapshot, the save touches only the footer links, stale versions return 409, the write needs settings.write, unsafe schemes are refused, and the public response carries only links with an address. The tests cover order, placeholders, an empty list, refused input, a caller without the permission and the public payload.

SPA side: this is where the feature fails. The shared API handler skips queries for signed-out users when it is given the authentication provider, and the new footer handler gives it one (M1). The state that holds the links is reset by the anonymous startup path (M2). The fetch runs per page, blocks other shell work and reports failures as page errors (M3). The code already has the right pattern in LoadAssistantIdentity. M1 to M3 rest on reading the code; I ran no targeted command.

Pages: on desktop the title, breadcrumb, menu entry and help text fit the content, placeholders are marked, and the footer order matches the editor in both themes. Icons are legible and the focus ring is clear in light and dark. The desktop rows are slightly misaligned (M7). On a phone the editor stacks well, but the version is stranded on a third footer row (M4).

Record: Results and How to validate cover the server change and the administrator view. They do not cover the footer as a signed-out visitor sees it in a browser, which the fix pass should add.
