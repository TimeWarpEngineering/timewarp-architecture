# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 2dc685b89cd326d3a244db49b56706076b6663bd..251b6017efa17a817e739c7083efba6706def1b6
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation, fixed in round 2. Signed-out visitors never saw the footer links because the handler passed the AuthenticationStateProvider to its base, which skips queries for signed-out users. The handler does not take that provider, and this round's delta keeps it that way.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation, fixed in round 2. The sign-out cleanup emptied the public links. ClearSiteSettings clears only the protected snapshot, and FooterLinksRefreshHandler reloads the links after ResetStore. This round's delta does not touch that code.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:39

Violation, fixed. A dropped connection during the footer read raised an error bar because ApiHandler rethrew the exception. The handler now overrides HandleRequestExceptions to true, so ApiHandler logs the exception and passes a problem to the silent HandleError. Nothing is thrown into the state pipeline. The state test now throws HttpRequestException after a successful read and expects the same links and no notification messages. The Design text about failed reads is now true.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:432

Opportunity, fixed in round 2. On a phone the version dropped to a row of its own. It now stays beside Site map with the icons on a full-width second row. The browser test still checks this layout, now with seven icons.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:258

Opportunity, fixed with the second option offered in round 2. The switch in TimeWarpPage.razor keeps its range arm, so an icon appended to the enum still compiles without a picture. The narrow-shell browser test now builds one link for each value of Enum.GetValues<FooterIcon>() and expects a visible svg for each, so a missing icon fails that test. CI runs the Playwright suite only nightly, so the failure would appear there and not on the pull request.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity, fixed in round 2. A refused save did not say which link was wrong. Each validation message now carries the row number and the field, and the endpoint tests assert the text.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:28

Opportunity, fixed in round 2. The controls in a desktop editor row did not line up. footer-links-page.png shows the labels, inputs, select and buttons on common lines.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/site-settings.cs:14

Opportunity, fixed in round 2. The Design regions describe the footer links list, its default, its setter and the load rule. The sentence about failed reads is fully true now that M3 is fixed.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/footer-link.cs:7

Violation, fixed. The API sent the icon field as 'Icon' while contract names are camelCase. The JsonPropertyName attribute is gone, so the API sends 'footerIcon' and storage uses 'FooterIcon'. The unreleased migration, its designer file and the model snapshot were regenerated with the same name and agree with each other. The endpoint test now asserts that each entry in the raw anonymous JSON has exactly address, footerIcon and name. I found no leftover reference to the old name or the old migration id.

## Evidence

- time-warp-page.png
- footer-links-page.png

## Reviewer summary

The change is clean: M3, M5 and M9, the three findings left open in round 2, are fixed, and I found no new problems.

I reviewed fix commit c6de0b7e5 at branch tip 251b6017e, the updated results, and the two listed screenshots. The implementer's restatement still matches the task, so there is no misread to record.

**Fixed in this round:**
- **M3:** A dropped connection during the footer read no longer shows an error bar. The current icons stay in place, and a test now covers a thrown connection error.
- **M5:** A browser test now renders every icon in the list, so a new icon without a picture fails that test. The switch itself still compiles without the new icon.
- **M9:** The API sends `footerIcon` in camelCase again. The unreleased migration, its designer file and the snapshot use the matching stored name, and a test checks the exact field names.

**Checks:** I ran no build, tests, audit or hooks. The recorded results for this fix pass show a clean build, 20 settings endpoint tests, 11 state tests, 2 browser tests and an audit with no failures. The template smoke test was recorded only for the first implementation, so CI is the check for this last small change.

**Follow-ups:**
- The icon test for M5 is in the Playwright suite, which CI runs only nightly. A missing icon would therefore show up overnight, not on the pull request.
- After deployment, an administrator still has to enter TimeWarp's own addresses at /Admin/FooterLinks and confirm a Discord invite that does not expire.
- A developer database that already applied the earlier, unreleased version of the migration needs to be recreated.

I added the review disposition (clean) to the Results in `work.md` and left it unstaged for the host.
