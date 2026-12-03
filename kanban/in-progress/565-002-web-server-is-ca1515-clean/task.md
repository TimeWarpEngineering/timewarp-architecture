# web-server is CA1515-clean

## Description

### Summary
Sort web-server's 54 reports and remove its project opt-out.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. web-server is referenced by `timewarp-testing`, the web integration tests and the
Playwright tests, so some of these types do have an outside caller.

### What
- Sort each reported type: used by one of the referencing test assemblies, required public by
  a framework (name the mechanism), or neither. Put the sorted list in the task notes.
- Make the "neither" types internal.
- Remove the web-server CA1515 opt-out 565-001 added. Add a narrow one only for a group that must
  stay public for one mechanism.

### Rules every child follows
- A type stays public only when another assembly in the solution uses it, or a framework
  requires it. Name the framework and the mechanism.
- Do not add `InternalsVisibleTo` to make a type internal. A type another assembly uses stays
  public.
- Where a group of types must stay public for one mechanism, use the narrowest opt-out that
  covers the group (for example an `.editorconfig` path section) with a one-line reason, not
  one suppression per type.
- CA1515 has a code fix. Use fix-all where it applies, then repair what breaks.
- Gates: `dev build` 0 warnings; `dev template-smoke` when template output changes.

## Goal (implementer restatement)

web-server is an application, so CA1515 flags its public types, and the project currently hides every one of them with a single `NoWarn`. I will list each reported type and mark it as named by another assembly in this solution, required public by a framework (naming the framework and the mechanism), or neither. The neither group becomes internal. The project-wide opt-out comes out. A type that must stay public gets a path opt-out only when a group shares one mechanism, with a one-line reason. I will not add `InternalsVisibleTo`. `./bin/dev build` finishes with 0 warnings. Template smoke runs because this host ships in the template.

Acceptance: the sorted list is in the notes; web-server reports no CA1515 and has no project-wide opt-out; `dev build` is 0 warnings and `dev template-smoke` passes.

## Checklist

- [x] The sorted list is in the notes
- [x] web-server reports no CA1515 with no project-wide opt-out
- [x] `dev build` 0 warnings; `dev template-smoke` passes

## Depends on

- 565-001

## Review

- Round 1: Done

## Notes

CA1515 reported 54 public types on the web-server application: the project directory plus `*-server.cs` under `features/` and `platform/`. `dotnet format analyzers` on `web-server.csproj --diagnostics CA1515` made each one internal. A type another assembly names was put back to public. Nothing stayed public for a framework. The web-server project built with all 54 internal, so no framework signature requires these types to be public. FastEndpoints already discovers an internal endpoint (the integration tests register internal `Endpoint` subclasses). `MapHub<ChatHub>` is in this assembly, so the hub can be internal. No `InternalsVisibleTo` was added. The friend assembly already on `web-server.csproj` is not why a type stays public.

### Another assembly names the type

Each file has one `.editorconfig` path section. The reason names the caller.

| Type | Caller |
| --- | --- |
| `Program` | timewarp-testing `WebApplicationHost<Web.Server.Program>` |
| `SiteMetadata` | web-server-integration-tests |
| `XaiChatRegistration` | web-server-integration-tests `ConfigureServices` |
| `IXaiChatClientFactory` | web-server-integration-tests implements it |
| `EntraAuthenticationRegistration` | web-server-integration-tests `AddNamedEntraScheme` |
| `EntraIssuerValidator` | web-server-integration-tests `Validate` |
| `EntraSchemeRegistrationLogHostedService` | web-server-integration-tests constructs it |
| `EntraTicketHttp` | web-server-integration-tests `HandleTicketAsync` |
| `HttpEntraChoiceTicketAccessor` | web-server-integration-tests registers it |
| `TipDiscoveryAlias` | `submit-tip-tests.cs` in web-jaribu-tests calls `IsAliasPath` |
| `SignOutAntiforgeryTokenEndpoint` | web-server-integration-tests `nameof` |
| `SignOutBrowserSessionEndpoint` | web-server-integration-tests `nameof` |
| `ChallengeEntraEndpoint` | web-server-integration-tests `typeof` filter |
| `AbuseRateLimitingModule` | `abuse-rate-limiting-tests.cs` in web-jaribu-tests reads the policy names |
| `PostgresDbModule` | web-server-integration-tests `ConfigureServices` |
| `DevelopmentEmailSender` | web-server-integration-tests resolves it |
| `MailOptions` | web-server-integration-tests configures it |
| `HttpAppBaseUrlAccessor` | web-server-integration-tests `GetRequestOrigin` |
| `HttpRequestHostAccessor` | web-server-integration-tests constructs it |
| `IdentitySessionCookieChallenge` | web-server-integration-tests reads `LoginPath` |
| `EntraLinkDefaults` | web-server-integration-tests reads `Scheme` |
| `CookieBrowserSessionService` | web-server-integration-tests registers it |
| `IdentitySessionCookieForwardingHandler` | web-server-integration-tests constructs it |
| `IdentitySessionDefaults` | web-server-integration-tests reads `CookieName` and `Scheme` |
| `LocalReturnUrl` | web-server-integration-tests `Sanitize` |

### Neither

These are internal. No other assembly names them. Mentions in comments, JSON keys, or a same-named type in another host do not count.

`WebMcpDiscoveryEndpoint`, `SampleOptions`, `ChatHub`, `ChatHubService`, `UploadFeedbackAttachmentBinder`, `UploadFeedbackAttachmentEndpoint`, `DownloadFeedbackAttachmentEndpoint`, `TranscribeAgentAudioEndpoint`, `PrincipalRoleClaimsTransformation`, `RoleResolutionFailureMiddleware`, `MarkdownContentNegotiation`, `MarkdownContentNegotiationMiddleware`, `MarkdownContentNegotiationExtensions`, `AssemblyAppVersionAccessor`, `AgentCallerPermissionScopeSource`, `PermissionRequirementHandler`, `HttpPaymentHttpContext`, `MailModule`, `UnconfiguredEmailSender`, `AgentCallerContext`, `HttpCurrentPrincipalAccessor`, `HttpRequestUserAgentAccessor`, `MockIdentityPrincipalHandler`, `AgentTokenAuthenticationHandler`, `SiteSettingsSeedHostedService`, `SiteSettingsSeedRegistration`, `HostedIdentitySessionAuthenticationStateProvider`, `AgentTokenDefaults`, `CredentialManagementDefaults`.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implementation: sorted the 54 reports; 29 types with no outside caller are internal; 25 stay public with a file opt-out (2026-12-03)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session e0a9181f-ec5c-4b48-b20e-5fd1a0498431, max-turns 500, Done — 2026-12-03T06:03:33Z
- Review oracle: claude-opus-5-5 (Claude Code, headless review node), effort 2, roster general, turn cap 120; round 1, disposition clean (2026-12-03)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 65fccc35-21c3-495f-8622-d5114b3a7ed7, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-03T06:06:07Z

## Results

web-server no longer silences CA1515 for the whole project. Of the 54 reported types, 29 have no outside caller and are internal. 25 stay public because another assembly names them. Each of those files has one `.editorconfig` path section, and the baseline records that count (`.editorconfig` CA1515 4 → 29) and drops the project entry. No framework required a type to stay public: FastEndpoints registered 77 endpoints on the host the tip runfile started, including endpoints that are now internal. No `InternalsVisibleTo` was added.

The sorted list is under Notes.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev template-smoke`.

Expect: the build finishes with 0 warnings. Template smoke prints `Template smoke SUCCEEDED`. web-server has no project-wide CA1515 opt-out. A public type in that project is one of the 25 files named in `.editorconfig`.

- `./bin/dev build` — exit 0 (122.9s). Warnings are errors, so the quiet success is 0 warnings. The build compiled `web-server-integration-tests` and `web-jaribu-tests`.
- `dotnet run --file source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs` — 12 passed, including `TipDiscoveryAlias_Given_`
- `dotnet run --file source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs` — 4 passed
- `tests/container-apps/web/web-server-integration-tests/**/*.cs` — not standalone runfiles (no `#if !JARIBU_MULTI`). CI runs them. The Release build compiled the project.
- `./bin/dev template-smoke` — exit 0 (`Template smoke SUCCEEDED`)
- `ganda repo audit` — exit 0, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing advisory)

### Review disposition

- Rounds: 1. Roster: general. Effort 2.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix entries and no escalations.
- The reviewer checked that the 25 public types are exactly the files with an `.editorconfig` section, and checked 14 of the named callers in test code. It found no outside code caller for the 29 internal types. `open-api-bearer-security-tests.cs` reads `AgentTokenDefaults` by reflection (`Assembly.GetType`), and that lookup still resolves on the internal type.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
