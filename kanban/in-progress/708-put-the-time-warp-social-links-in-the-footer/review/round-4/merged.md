# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 66f29c96a83da71d37b4323aa0ce0b1f4dbe955e..97dc1f01a163a1b22ecf924fea3d4b5ef04cf79f
- Round: 4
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

Violation, fixed in round 2. Signed-out visitors never saw the footer links because the handler passed the AuthenticationStateProvider to its base, which skips queries for signed-out users. The handler no longer takes that provider. The round 4 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation, fixed in round 2. The sign-out cleanup emptied the public links. ClearSiteSettings now clears only the protected snapshot, and the links reload after a store reset. The round 4 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:39

Violation, fixed in round 3. A dropped connection during the footer read raised an error bar. The handler now handles request exceptions silently and keeps the current links, and a state test covers a thrown HttpRequestException. The round 4 delta does not touch this code.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:432

Opportunity, fixed in round 2. On a phone the version dropped to a row of its own. It now stays beside Site map with the icons on a second row, as time-warp-page.png shows.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:258

Opportunity, fixed in round 3. An icon added to the enum could compile without a picture. The narrow-shell browser test now renders every FooterIcon value and expects a visible svg for each. CI runs that suite only nightly.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity, fixed in round 2. A refused save did not say which link was wrong. Each validation message now carries the row number and the field, and the endpoint tests assert the text.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:28

Opportunity, fixed in round 2. The controls in a desktop editor row did not line up. footer-links-page.png shows labels, inputs, select and buttons on common lines.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/site-settings.cs:14

Opportunity, fixed in round 2. The Design regions now describe the footer links list, its default, its setter and the load rule.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/footer-link.cs:7

Violation, fixed in round 3. The API sent the icon field as 'Icon' while contract names are camelCase. It now sends 'footerIcon', the unreleased migration stores 'FooterIcon', and an endpoint test asserts the exact JSON names. The round 4 delta does not touch this code.

## Evidence

- time-warp-page.png
- footer-links-page.png

## Reviewer summary

The round 4 delta is clean: both test failures behind the red CI run are fixed, and I found no new problems. All nine earlier findings stay fixed.

I reviewed fix commit f0fc5686b at branch tip 97dc1f01a. It changes two test files and no product code. The implementer's restatement still matches the task, so there is no misread to record.

**The two CI failures (run 52208852930):**
- **Integration job:** the migration replay test failed with a FormatException, because EF treats raw SQL as a format string and the new JSON default contains braces. The test now escapes the braces, so PostgreSQL receives the original script. Every assertion is unchanged. Deployment uses the migrations bundle, so this was a fault in the test only.
- **Fast job:** the test that lists the SiteSettings constructor parameters did not expect the new `footerLinks`. The updated list matches the generated constructor, and the reason is recorded in the results.

**Checks:** I ran no build, tests, audit or hooks. The recorded results show a clean build, both changed test files passing, and an audit with no failures and one warning.

**Before merging:**
- CI has not confirmed the fix. PR #915 shows no checks for the pushed commit f0fc5686b.
- GitHub reports the PR as conflicting. A trial merge of that commit with master conflicts only in this task's `work.md`. The local tip 97dc1f01a merges cleanly but was not pushed when I checked.

**After deployment:** an administrator still has to enter TimeWarp's own addresses at /Admin/FooterLinks and confirm a Discord invite that does not expire.

I updated the review disposition in `work.md` to four rounds and left it unstaged for the host.
