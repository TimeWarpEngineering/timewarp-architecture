# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 66f29c96a83da71d37b4323aa0ce0b1f4dbe955e..97dc1f01a163a1b22ecf924fea3d4b5ef04cf79f
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation, fixed in round 2. Signed-out visitors never saw the footer links because the handler passed the AuthenticationStateProvider to its base, which skips queries for signed-out users. The handler no longer takes that provider. The round 4 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation, fixed in round 2. The sign-out cleanup emptied the public links. ClearSiteSettings now clears only the protected snapshot, and the links reload after a store reset. The round 4 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:39

Violation, fixed in round 3. A dropped connection during the footer read raised an error bar. The handler now handles request exceptions silently and keeps the current links, and a state test covers a thrown HttpRequestException. The round 4 delta does not touch this code.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:432

Opportunity, fixed in round 2. On a phone the version dropped to a row of its own. It now stays beside Site map with the icons on a second row, as time-warp-page.png shows.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:258

Opportunity, fixed in round 3. An icon added to the enum could compile without a picture. The narrow-shell browser test now renders every FooterIcon value and expects a visible svg for each. CI runs that suite only nightly.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity, fixed in round 2. A refused save did not say which link was wrong. Each validation message now carries the row number and the field, and the endpoint tests assert the text.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:28

Opportunity, fixed in round 2. The controls in a desktop editor row did not line up. footer-links-page.png shows labels, inputs, select and buttons on common lines.

### M8 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-identity/settings/site-settings.cs:14

Opportunity, fixed in round 2. The Design regions now describe the footer links list, its default, its setter and the load rule.

### M9 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-identity/settings/footer-link.cs:7

Violation, fixed in round 3. The API sent the icon field as 'Icon' while contract names are camelCase. It now sends 'footerIcon', the unreleased migration stores 'FooterIcon', and an endpoint test asserts the exact JSON names. The round 4 delta does not touch this code.

## Reviewer notes

Reviewed the delta since round 3 (251b6017e..97dc1f01a). Its only non-kitchen changes are two test files in f0fc5686b. I compared them with the failed jobs of CI run 52208852930, the generated SiteSettings golden, the migration, the task and the recorded results.

Integration job: the log shows one failed test, Deployment_script_should_create_a_fresh_database_and_replay_without_changes, with a FormatException. ExecuteSqlRawAsync reads its SQL as a composite format string, and the FooterLinks migration is what brings a JSON default with braces into the script. Doubling the braces makes the formatted output equal the generated script. Both runs use the escaped text, and the assertions on applied migrations, role count and pending migrations are unchanged. The Design region explains the escape. The deploy path uses the migrations bundle and no other code in the repository runs a generated script this way, so there is no matching product fault.

Fast job: the log shows one failed test, SiteSettings_Should_KeepPrivateConstruction. The expected parameter list now has footerLinks before version, which matches the generated constructor in the golden. This is a deliberate contract change with its reason recorded in the results, so it does not weaken the check. The assertions for a single private constructor remain.

The recorded results cover this pass with a build, both changed test files and the audit. I ran no gates and no targeted test command. PR #915 shows no checks yet for the pushed fix commit. GitHub reports a conflict there, which a trial merge narrows to this task's work.md; the local tip merges cleanly with master.

Screenshots, judged as product pages: the title 'Footer links' matches the editor below it, the help sentence explains the allowed addresses and the hidden placeholder, and the rows and buttons line up. The signed-out home page at 360px shows six centered icons under Site map and the version, with a clear focus ring on X. The delta changes no markup or CSS, so both images are still current. I have no visual findings.
