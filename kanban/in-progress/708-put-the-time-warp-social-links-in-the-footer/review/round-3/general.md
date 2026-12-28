# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 2dc685b89cd326d3a244db49b56706076b6663bd..251b6017efa17a817e739c7083efba6706def1b6
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation, fixed in round 2. Signed-out visitors never saw the footer links because the handler passed the AuthenticationStateProvider to its base, which skips queries for signed-out users. The handler does not take that provider, and this round's delta keeps it that way.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation, fixed in round 2. The sign-out cleanup emptied the public links. ClearSiteSettings clears only the protected snapshot, and FooterLinksRefreshHandler reloads the links after ResetStore. This round's delta does not touch that code.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:39

Violation, fixed. A dropped connection during the footer read raised an error bar because ApiHandler rethrew the exception. The handler now overrides HandleRequestExceptions to true, so ApiHandler logs the exception and passes a problem to the silent HandleError. Nothing is thrown into the state pipeline. The state test now throws HttpRequestException after a successful read and expects the same links and no notification messages. The Design text about failed reads is now true.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:432

Opportunity, fixed in round 2. On a phone the version dropped to a row of its own. It now stays beside Site map with the icons on a full-width second row. The browser test still checks this layout, now with seven icons.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:258

Opportunity, fixed with the second option offered in round 2. The switch in TimeWarpPage.razor keeps its range arm, so an icon appended to the enum still compiles without a picture. The narrow-shell browser test now builds one link for each value of Enum.GetValues<FooterIcon>() and expects a visible svg for each, so a missing icon fails that test. CI runs the Playwright suite only nightly, so the failure would appear there and not on the pull request.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity, fixed in round 2. A refused save did not say which link was wrong. Each validation message now carries the row number and the field, and the endpoint tests assert the text.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:28

Opportunity, fixed in round 2. The controls in a desktop editor row did not line up. footer-links-page.png shows the labels, inputs, select and buttons on common lines.

### M8 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-identity/settings/site-settings.cs:14

Opportunity, fixed in round 2. The Design regions describe the footer links list, its default, its setter and the load rule. The sentence about failed reads is fully true now that M3 is fixed.

### M9 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-identity/settings/footer-link.cs:7

Violation, fixed. The API sent the icon field as 'Icon' while contract names are camelCase. The JsonPropertyName attribute is gone, so the API sends 'footerIcon' and storage uses 'FooterIcon'. The unreleased migration, its designer file and the model snapshot were regenerated with the same name and agree with each other. The endpoint test now asserts that each entry in the raw anonymous JSON has exactly address, footerIcon and name. I found no leftover reference to the old name or the old migration id.

## Reviewer notes

Reviewed the round 2 fix delta (c6de0b7e5, 8 product and test files) at branch tip 251b6017e against M3, M5 and M9, the task, the restatement and the recorded results. All three are fixed, and the delta adds no new defect.

M3: I followed the new override through ApiHandler. A thrown request is logged, turned into a problem and passed to the silent HandleError, so it never reaches the state pipeline. The new test case throws HttpRequestException and checks both the links and the notifications.

M5: the browser test loops over every enum value and expects a visible picture for each. The range arm in the switch stays, which round 2 allowed when a test covers it.

M9: the attribute is removed. The entity configuration writes its default and its values with the same serializer options, so the stored name matches the regenerated migration, designer and snapshot. The migration still sorts after the latest one on the local master, which has no newer migration. A search found no leftover use of the old field name or migration id.

Screenshots, judged as product pages: 'Footer links' matches the editor below it, the help sentence explains the allowed addresses and the blank placeholder, and the rows line up. The signed-out home page at 360px shows six centered icons under Site map and the version, with a clear focus ring on X. The delta changes no markup or CSS, so the earlier screenshots still apply. I have no visual findings.

The recorded results cover this fix pass with a build, the three changed test files and the audit. I ran no gates and no targeted command.
