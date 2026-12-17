# Evidence, task 630

Captured by `DarkTheme_Given_Shell.DarkLogo_Should_Paint_First_On_Dark_And_Follow_The_Toggle`
(in-process web host, Chromium) with `BrandOptions:LogoSrcDark` bound to `icon-512.png`.
`dev run` could not start in this worktree: the master worktree's AppHost already held both
launch profiles' ports (22124, 15217), and this walk did not stop another session's app.

- evidence/time-warp-page.png route / principal anonymous (dark OS, Blazor aborted: first paint) look at the app-bar logo, which is LogoSrcDark (icon-512.png) and not the TimeWarp wordmark; covers TimeWarpPage, TimeWarpPage.razor.css
- evidence/time-warp-page-light.png route / principal anonymous (after the theme button switches to light) look at the app-bar logo, back to LogoSrc (timewarp-horizontal.svg); covers TimeWarpPage, TimeWarpPage.razor.css
- evidence/time-warp-focused-page.png route /Login principal anonymous (dark OS, first paint) look at the focused-page logo, which is LogoSrcDark; covers TimeWarpFocusedPage, TimeWarpFocusedPage.razor.css
- evidence/brand-sample.png route /DesignSystem/brand principal new passkey user with the Developer role (dark) look at the Brand card logo (LogoSrcDark), the "Dark logo: icon-512.png" line, and the usage snippet; covers BrandSample, BrandSample.razor.css
