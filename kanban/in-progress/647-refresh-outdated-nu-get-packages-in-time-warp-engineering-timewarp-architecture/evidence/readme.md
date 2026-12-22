# Evidence for task 647

The only file in this diff the evidence gate counts as UI is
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
