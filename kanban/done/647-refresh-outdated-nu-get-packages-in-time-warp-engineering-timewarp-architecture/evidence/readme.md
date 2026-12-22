# Evidence for task 647

The one file in this diff the evidence gate counts as UI is
`tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs`
(its name contains `page-registry`). It is a test file with no route; its edit renames lambda
parameters (TWA0023) and nothing else. The shot shows the side navigation that `PageRegistry`
builds, rendered on the bumped TimeWarp.State, Mediator and DevTools packages.

Captured in Chromium against the in-process web-server and WASM SPA by
`AssistantOff_Given_Wasm.Admin_Should_Turn_Ask_Off_From_Setup_And_Back_On_From_Admin_Ai`
(`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/assistant-off-playwright-tests.cs`).
`dev run` could not start in this worktree: another session's AppHost held both launch profiles'
ports (15217, 22124), and this walk did not stop another session's app.

- evidence/page-registry-tests.png route /Admin/Setup principal first passkey account (Administrator, shown as "Member") look at the side navigation from PageRegistry: Home, the Admin group open with Setup active (NavigationMatch), Roles, Principals, Feedback review, Authentication, AI, and the External group; covers page-registry-tests

## Page routes

The gate also asks for one shot per route that `page-registry-tests.cs` names. No page file changed;
the shots show those pages rendered on the bumped packages. Captured in Chromium at 1280x900 against this
branch's in-process web-server, WASM SPA and a real Postgres database, by a throwaway Playwright test that was
deleted after the run. One account was used for all six: the first passkey account, which is Administrator, with
the Developer role added for /DesignSystem/ and /Counter. The app shows its name as "Member". It filed the two
feedback items first.

- evidence/page.png route / principal first passkey account (Administrator + Developer, shown as "Member") look at the welcome cards, the "Signed in" card with the avatar and the Settings and Admin links, and Home active in the side navigation
- evidence/admin-roles.png route /Admin/Roles principal first passkey account (Administrator + Developer, shown as "Member") look at the four roles with their permission badges, the New Role button, and Roles active in the side navigation
- evidence/admin-principals.png route /Admin/Principals principal first passkey account (Administrator + Developer, shown as "Member") look at the principal row (Human, Keyed, active), the search box, and Principals active in the side navigation
- evidence/admin-feedback.png route /Admin/Feedback principal first passkey account (Administrator + Developer, shown as "Member") look at the two filed items newest first, the filter bar, the Owner links, and Feedback review active in the side navigation
- evidence/design-system.png route /DesignSystem/ principal first passkey account (Administrator + Developer, shown as "Member") look at the parts catalog with All selected, the Brand and Color Tokens cards, and Design System active in the side navigation
- evidence/counter.png route /Counter principal first passkey account (Administrator + Developer, shown as "Member") look at both counter displays at 3 (one shared TimeWarp.State store), the State actions buttons, and Counter active in the side navigation
