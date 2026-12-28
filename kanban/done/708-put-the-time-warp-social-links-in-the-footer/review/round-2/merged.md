# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b0b64cd5cea685c8afbb18a9021050a11d60e691..2dc685b89cd326d3a244db49b56706076b6663bd
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation, fixed. Signed-out visitors never saw the footer links because the handler passed the AuthenticationStateProvider to its base, which skips queries for signed-out users. The handler no longer takes that provider. A state test covers the signed-out fetch, and time-warp-page.png shows six icons for a signed-out visitor.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.cs:56

Violation, fixed. The sign-out cleanup emptied the public links. ClearSiteSettings now clears only the protected snapshot. The authentication listener loads the links at startup and after a principal change, and FooterLinksRefreshHandler reloads them after ResetStore. State tests cover the cleanup and the reset.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.fetch-footer-links.cs:25

Violation, partly fixed. The load moved out of TimeWarpPage and an HTTP error response is now silent, but a dropped connection still raises an error bar. Trigger (produced): the network drops, or the server is unreachable, while the footer read runs. HttpApiService catches only cancellation, so HttpRequestException reaches ApiHandler. ApiHandler rethrows it because HandleRequestExceptions is false. StateTransactionBehavior in TimeWarp.State 12.0.0-beta.26 then publishes ExceptionNotification (confirmed by decompiling the pinned package), and ExceptionNotificationHandler adds an error message bar with the raw exception text. Impact: a decorative read still interrupts any page, and the new Design text in site-settings-state.cs ('Failed reads leave the current icons in place without a notification') is false for this case. Fix: add 'protected override bool HandleRequestExceptions => true;' to this handler, so a thrown request goes through the silent HandleError. Recurrence: extend Keep_Public_Footer_Links_After_Anonymous_Cleanup_And_Failed_Read with a scripted service that throws HttpRequestException, and expect the links to remain and NotificationState.Messages to be empty. LoadAssistantIdentity has the same older gap, which is outside this change.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:432

Opportunity, fixed. On a phone the version dropped to a row of its own. Below 880px the icons now take a full-width second row, and the version stays on the first row beside Site map. The narrow-shell browser test checks this with six links, and all four phone screenshots show it.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:292

Opportunity, partly fixed. The icon is now a closed enum and the select list is built from it, but the switch does not catch a new icon added at the end. Trigger (produced by the next icon someone appends after Link): the arm '< FooterIcon.GitHub or > FooterIcon.Link => throw' also matches the new member, so the compiler treats the switch as complete. I ran one targeted throwaway program in /tmp ('dotnet run a.cs') because this was a suspected bug: an enum with an appended member and the same range arm compiled with warnings as errors, then threw ArgumentOutOfRangeException. Impact: the editor offers the new icon and the save is accepted, then the footer throws while rendering on the pages that show it. Before the fix it fell back to the plain link icon. Fix: remove the range arm so that a missing named member is reported as CS8509, which is an error here, and set only CS8524 (unnamed values) to none in .editorconfig with a reason. The validator already refuses unnamed values with Enum.IsDefined. If that setting is not wanted, add a render test that loops over Enum.GetValues<FooterIcon>() and renders each one. Recurrence: either option makes a missing icon fail the build or the tests.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/update-footer-links/update-footer-links-contracts.cs:29

Opportunity, fixed. A refused save did not say which link was wrong. The validator now has separate messages for a missing list, too many links, a missing entry, the name, the address and the icon. Each entry message carries the row number, and the endpoint tests assert the exact text.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/FooterLinksPage.razor.css:28

Opportunity, fixed. The controls in a desktop editor row did not line up. Labels and controls now share a two-row subgrid, and both 1440px screenshots show the labels, inputs, select and buttons on common lines.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/site-settings.cs:14

Opportunity, fixed. The Design regions of site-settings.cs, the entity configuration, site-settings-state.cs and TimeWarpPage.razor now describe the third jsonb list, its default, its own setter and the load rule. The sentence about failed reads becomes fully true once M3 is fixed.

### M9 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-identity/settings/footer-link.cs:7

Violation. The fix pass changed the icon's JSON name on the API from 'icon' to 'Icon'. Trigger (produced): any GET or PUT of api/settings/footer-links, and the site settings response. The property was renamed to FooterIcon and given JsonPropertyName("Icon") to match the stored JSON, but that attribute also overrides the contract's camelCase policy. A link is now sent as {"name":…,"address":…,"Icon":…}; the same throwaway program used for M5 confirmed this output. Impact: it breaks the rule in the ContractSerializationDefaults Design region that contract JSON names are camelCase. A client that reads 'icon' by exact case finds nothing, and the seam options themselves are case-sensitive. The SPA works only because both sides use the same attribute. Fix: remove the JsonPropertyName attribute, so the API sends 'footerIcon' and storage uses 'FooterIcon', and regenerate the unreleased FooterLinks migration, its designer file and the snapshot so the default uses the same name. If the short name is preferred, keep the storage name in the EF converter's own options and not on the contract type. Recurrence: in footer-links-endpoint-tests.cs, assert the property names in the raw anonymous JSON that the test already reads.

## Evidence

- time-warp-page.png
- footer-links-page.png
- time-warp-page-dark.png
- footer-links-page-dark.png
- footer-links-page-phone.png
- footer-links-page-phone-dark.png

## Reviewer summary

Six of the eight round 1 findings are fixed. M3 and M5 are only partly fixed, and the fix pass added one new problem, M9. The change needs another small fix pass.

I reviewed fix commit ec4fd839d at branch tip 2dc685b89, along with the recorded results and all six screenshots. The implementer's restatement still matches the task, so there is no misread to record.

**Fixed:** Signed-out visitors now see the links (M1). The links survive sign-out cleanup and reload after a store reset (M2). On a phone the version sits beside Site map, above the icons (M4). A refused save names the row and field (M6). The desktop editor rows line up (M7). The Design notes describe the footer links (M8).

**Still open:**
- **M3:** An HTTP 500 is now silent, but a dropped connection still shows an error bar. The request throws, and the state pipeline turns that exception into a message. One override fixes it.
- **M5:** The icon list is now an enum, but an icon added at the end still compiles without a picture. It then throws when the footer renders. Before this fix it showed the plain link icon.
- **M9 (new):** The API now sends the icon field as `Icon`, while every other contract field is camelCase.

**Checks:** I ran no build, test suite, audit or hook. The recorded results cover the fix pass with a clean build, 20 settings endpoint tests, 11 SPA tests, 2 browser tests and the audit. I ran one small throwaway program in /tmp for M5 and M9. It confirmed that the appended enum member compiles and then throws, and that the field serializes as `Icon`. For M3, I decompiled the pinned TimeWarp.State package and confirmed it publishes the error notification.

**Follow-up:** After deployment, an administrator still has to enter TimeWarp's own addresses, as the results say.

## Reviewer detail

fix pass needed for open findings M3, M5, M9
