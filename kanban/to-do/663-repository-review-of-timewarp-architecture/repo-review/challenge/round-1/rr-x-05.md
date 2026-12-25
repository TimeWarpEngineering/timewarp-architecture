# RR-x-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-05 against the review standard, the finding's evidence, and the cited code. Reading those now.

The finding claims the template smoke misses leftover names. I'll read the cited sources and the checks that already search for them.

RR-x-05 Revise

The missing scan is real. The brand smoke is not a check for these leftovers, and the cause, the trigger, the impact, and the remedy do not match the four leaks.

`AssertRebrandLeavesNoTemplateBrand` reads text only under `web-spa/wwwroot` and `web-server/components/App.razor` (`template-smoke-brand-surfaces.cs:100-116`). It looks for `timewarp` and `#55409c` after stripping an allowlist (`:67-77`) that includes `github.com/TimeWarpEngineering/timewarp-*`. It never opens `Directory.Build.props`, `tools/`, test settings, `NavMenu.razor`, or `WebAuthnOptions`. `check-client-names` searches this repository for `crunchit` and `copic` (`documentation/developer/client-names.txt:6-7`). Its command is excluded from the pack (`template.json:39`, `:50`), so it does not run on a generated app.

The cause is wrong. `sourceName` is `TimeWarp.Architecture` (`template.json:16`). `appNameKebab` replaces `timewarp-architecture` only after six prefixes, and its description says repository URLs are not among them (`template.json:236-247`). Author, license, and the old tenant are neither token.

What is left:

- Every generated app keeps `Authors` Steven T. Cramer, this repository’s `RepositoryUrl` and `PackageProjectUrl`, and `PackageLicenseExpression` Unlicense (`source/Directory.Build.props:25-29`; line 24 is `<Version>`). web-server and api-server import `msbuild/open-api-document-metadata.props:10-20`. `OpenApiDocumentInfo.ApplyAsync` writes that URL and license into the document (`open-api-document-info.cs:80-81`). A default web app also renders the same URL in the nav (`NavMenu.razor:208`). Copying the current allowlist across more files would still accept that URL, and a `timewarp` search does not match the author or `Unlicense`.
- Every generated app’s dev CLI still has `DefaultDisplayName = "TimeWarp Architecture Dev"` (`entra-setup.cs:20`). The space form is not `sourceName`. Nothing shows it until `dev entra setup`.
- A default web app’s two test `appsettings.json` files still hold `thefreezeteam` and client id `f61bdae5-1d7e-4bab-8a51-ccf0c28db536`. No `.cs` file names `AzureAd`, so the running app does not show it. `!web` excludes `tests/container-apps/web/**` (`template.json:116`). The same generate does show `https://thefreezeteam.com/` in the nav (`NavMenu.razor:205`), which a `timewarp` search also misses.
- A default web app’s passkey name stays `TimeWarp Architecture` (`web-authn-options-application.cs:109` and `web-server/appsettings.json:78`). The binder uses the JSON value. `WebAuthnRelyingParty`’s Design says `Name` is what the platform passkey UI shows (`webauthn-relying-party.cs:7`), and selection copies `RpName` through (`web-authn-relying-party-selection-application.cs:44`). `ProductName` is the dotted token (`brand-options.cs:40`, `appsettings.json:40`), so generation already rewrites the visible brand and leaves the passkey name. `!web` drops both files (`template.json:109`). A bound getter that falls back to `ProductName` is the freeze `BrandOptions` already refuses (`brand-options.cs:14-17`).

Corrected claim: Opportunity. Nothing fails a generated app for identity that `sourceName` does not rewrite. On a default generate, OpenAPI publishes this repository’s URL and the Unlicense, the nav links to that repository and to thefreezeteam.com, and a passkey ceremony shows “TimeWarp Architecture”. The entra constant is in every variant and is used only by `dev entra setup`. The test `AzureAd` blocks ship only with web and have no reader. Fix the package properties and the nav URL as in RR-template-02, the entra constant as in RR-dev-cli-10, and delete the unread `AzureAd` sections. Set both `RpName` sites to `TimeWarp.Architecture` so `sourceName` rewrites them, or have the ceremony read the bound `BrandOptions.ProductName` (`web-server.csproj:82` already references web-spa). Recurrence stays the child checks: evaluated package properties other than package references, the space form under `tools/` and in `RpName`, and deletion of those `AzureAd` sections. One widened `timewarp` sweep does not see the author, the license, or thefreezeteam, and the current allowlist hides this repository’s URL.

ORACLE_RESULT: Done

Status: complete
