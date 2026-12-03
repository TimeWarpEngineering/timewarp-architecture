# web-spa is CA1515-clean

## Description

### Summary
Sort web-spa's 539 reports and remove its project opt-out.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. 36 of the reports are on `.razor.cs` files. A Blazor component's partial class has
to be public, so those stay. The other 503 have not been sorted.

### What
- Keep the component partials public with one narrow opt-out that names Blazor components as
  the reason. Check whether `.razor` files with no code-behind also report, and cover them
  the same way.
- Sort the other 503: used by another assembly (the SPA integration tests, web-server for
  server render), required public by a named mechanism (TimeWarp.State actions and handlers,
  mediator, JSON source generation, JS interop, dependency injection of a public service into
  a public component), or neither. Put the counts per bucket and the mechanisms found in the
  task notes.
- A public component's public or protected members cannot expose an internal type. Where
  making a type internal breaks that, the type stays public and that is its mechanism.
- Make the "neither" types internal.
- Remove the web-spa CA1515 opt-out 565-001 added.
- If one mechanism accounts for most of the 503 and has no narrow opt-out shape, stop after
  the sort, record it, and propose the opt-out shape in the notes.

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

web-spa hides every CA1515 report behind one project `NoWarn`. A public type means another assembly in this solution names it, or a framework requires it. I sort the reports, keep Blazor component partials public under one path opt-out (and check a `.razor` file with no code-behind), and put the rest in three buckets: another assembly names it, a named mechanism requires it, or neither. The neither types become internal and the project opt-out comes out. A public or protected member on a public component cannot expose an internal type, so that type stays public and the notes name the member. If one mechanism covers most of the non-component reports and has no narrow opt-out, I stop after the counts and write the proposed shape.

The fix pass puts back every type and member that was internal before this task. Test projects already see those through InternalsVisibleTo, and the task does not make an internal type public. The opt-outs and the CA1055 suppression that existed only for that widening come out, and the StateAccess generator emits an internal `BaseHandler` again. Each remaining opt-out names the web-server member or the test type that keeps the type public, and files that share that reason sit in one section. The notes say both directions: public types with no consumer became internal, and nothing that was internal became public.

This pass corrects the `IWebServerApiService` reason. `web-spa-integration-tests` is already a friend, so `ScriptedProfileApi` does not force the interface to stay public. web-server is not a friend. `HostedIdentitySessionAuthenticationStateProvider` takes `IWebServerApiService` in its constructor, and that `-server` file compiles into web-server. The opt-out names that constructor. The interface stays public.

Acceptance: the counts and mechanisms are in the notes; web-spa reports no CA1515 and has no project-wide opt-out; `./bin/dev build` finishes with 0 warnings and `./bin/dev template-smoke` passes; the SPA integration tests still pass. No previously internal type is public. The `IWebServerApiService` section names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor.

## Checklist

- [x] Counts per bucket and the mechanisms are in the notes
- [x] web-spa reports no CA1515 with no project-wide opt-out
- [x] `dev build` 0 warnings; `dev template-smoke` passes
- [x] The SPA still runs: the web integration tests pass
- [x] The `IWebServerApiService` opt-out names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor

## Results

web-spa no longer suppresses CA1515 for the project. Of the 539 reports, 133 moved from public to internal. The other 406 stay public for the mechanisms in Notes. Nothing moved from internal to public. The types round 1 listed (`SearchDebouncer`, `BaseHandler`, `ApiHandler`, `DesignSystemPartLookup`, and the rest of that list, plus the members on `XaiApiKeyState`, `ApplicationState`, `WeatherForecastsState`, `NotificationState`, `FilterBar`, and `LoginPage`) are internal again. The StateAccess generator emits an internal `BaseHandler`. The existing InternalsVisibleTo friends are unchanged.

This fix pass changes one comment. The `IWebServerApiService` section names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor. `web-spa-integration-tests` is a friend (`web-spa.csproj`), so `ScriptedProfileApi` is not the reason the interface stays public. The constructor is in `hosted-identity-session-authentication-state-provider-server.cs`, which the server layer compiles into web-server. No page, type, or member changed.

`LoginPage.razor` and `FilterBar.razor` match the base again, so this fix does not change a page. The shots from the first pass are still in `evidence/`.

- [evidence/login-page.png](evidence/login-page.png) route `/Login` principal anonymous look at the Sign in card, Sign in with a passkey, and Create account
- [evidence/filter-bar.png](evidence/filter-bar.png) route `/Admin/Feedback` principal administrator look at the Filter toolbar: search titles, status, kind, severity, and Show closed

### How to validate

Smoke: `./bin/dev build`, then read the `IWebServerApiService` section in `.editorconfig`.

Expect: build exits 0; the section names `HostedIdentitySessionAuthenticationStateProvider`'s constructor and does not name `ScriptedProfileApi`.

Gates (implement-fix-3):

- `./bin/dev build` — passed (133.7s)
- No test file added or edited. The diff is the comment on the existing CA1515 section; no production type changed, so no covering test was run.
- `ganda repo audit` — pass, 43 passed, 0 failed, 1 warning (vscode-window-icon, already present)

The prior fix pass still stands for the visibility edits: generator class 3 succeeded, web-spa integration tests 728 succeeded, template smoke SUCCEEDED. This diff does not touch those files.

### Review disposition

- Disposition: **clean**. 3 rounds, roster general. Effort was 3 for rounds 1 and 2 and 1 for round 3.
- Final counts: bug 0 open / 1 fixed; suggestion 0 open / 1 fixed; nit 0 open / 2 fixed. Nothing is wontfix and nothing was escalated.
- Artifacts: `review/review-framework.md`, `review/round-3/merged.md` (the final ledger), `review/disposition.md`.

## Learnings

- Review round 1 (2026-12-03): the implementer restatement matches the task, so there was no misread. The problem was in how the work was done. Removing `InternalsVisibleTo` to find which types the test assemblies name is a fine way to find them. The types it finds that are already internal must stay internal once the friends are back. The task's rule *keeps* a public type public and never makes an internal type public (M1).
- Review round 2 M4 (2026-12-03): a friend assembly is not the consumer that keeps a type public. Name the non-friend member. `web-spa-integration-tests` already sees `IWebServerApiService`; web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor is the consumer.

## Review

- Round 1: M1, M2, and M3 addressed on this fix pass. Round 2 reviews that diff.
- Round 2 (2026-12-03, general, effort 3): M1, M2, and M3 are fixed. New finding M4 (nit): the `IWebServerApiService` opt-out named a friend test as its consumer. Counts: bug 0 open / 1 fixed; suggestion 0 open / 1 fixed; nit 1 open / 1 fixed. See `review/round-2/merged.md`.
- Round 2 M4 is addressed on this fix pass. The section names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor. Round 3 reviews that diff.
- Round 3 (2026-12-03, general, effort 1): M4 is fixed. The comment names the web-server constructor, and web-server is not a web-spa friend. No new findings. Disposition: clean. See `review/round-3/merged.md` and `review/disposition.md`.
- Round 3: Done
## Notes

Measured with the project opt-out lifted: 539 CA1515 reports, 36 on `*.razor.cs` and 503 on other `.cs` files. `.razor` files with no code-behind report none. The generated Razor class is not analyzed, so there is nothing further to opt out for those files.

`dotnet format analyzers --diagnostics CA1515` did not apply. `CSharpMakeTypesInternalFixer` throws `Sequence contains no matching element` on the modifier-less partials (`partial class AuthorizationState` and the other state and component parts whose `public` keyword is on a different file). The visibility edit was applied on the declaration lines the diagnostic named.

TimeWarp.State does not require actions or handlers to be public. The 12.0.0-beta.20 generator reaches an internal action; only a private or protected action is unreachable. Handlers in this project were already internal. An action or action set stays public only when another assembly constructs it.

Each of the 539 declaration sites is in one bucket:

| Bucket | Count | Why it stays public, or why it became internal |
| --- | ---: | --- |
| Blazor code-behind | 36 | The Razor compiler emits `public partial class`. An internal code-behind is CS0262. One opt-out: `**/*.razor.cs`. |
| Neither | 133 | No other assembly names them, and no framework mechanism requires them. Now `internal`. |
| Tests construct the action | 194 | 97 `Action` types and 97 action-set types. web-spa integration tests construct them. TimeWarp.State would accept them as internal. |
| JSON source generation | 45 | `StateJsonContext` is public because web-server reads `StateJsonContext.Default`. The generator emits public `JsonTypeInfo<T>` properties, so each `[JsonSerializable]` state, `BaseCacheableState`, and the nested types those properties expose stay public. Opt-out: `features/**/*state*.cs`, plus the individual nested-type files whose names do not contain `state`. |
| Component contract | 30 | A public component's public or protected member, base, or type constraint cannot expose an internal type (CS0050, CS0051, CS0053, CS0060). Includes parameter enums and records, `SafeMarkdown` (a `ComponentBase` with no `.razor` file; an internal one is RZ10012), `RovingValueGroup`, and `IBaseAction`. |
| web-server or the test host names the type | 18 | web-server calls `Program.ConfigureServices`, brand and manifest types, `IWebServerApiService`, `BlazorSettings`, `StateJsonContext`, and the scripts it emits. timewarp-testing registers `MockAccessTokenProvider`. Integration tests call `AddWebSpaGeneratedMediator`, so `SpaGeneratedMediator` is public. `AddGeneratedMediator` stays internal to the emitting assembly. |
| StateAccess `BaseComponent` | 1 | The generator emits `public partial class BaseComponent` because public components inherit it. The diagnostic is on `base-component.auth.cs`, which has no modifier of its own. |
| Public member exposes a further type | 82 | After the types above were public, the compiler reported the parameter, return, and base types they expose. Those stay public for that reason. |

No single mechanism was most of the 503 in a shape that had to stop the sort. The action sets the tests name sit in the same `*state*.cs` files as the JSON state partials, so the state glob already covers them.

`BaseHandler` stays internal, and the StateAccess generator emits an internal partial. Integration tests name `ApiHandler` through the existing InternalsVisibleTo friends, so the base stays internal. `ApiHandler.Publisher` stays a protected readonly field. `DesignSystemPartLookup` stays internal, so `Url` has no CA1055 suppression.

InternalsVisibleTo was taken off web-spa while the consumers were compiled, so the compiler named every type another assembly uses. The five existing friend assemblies are restored. No new friend was added. Types that were already internal, and that only the friends name, stayed internal after the friends came back.

The project `NoWarn` for CA1515 is removed. What remains public is opted out per path, with the consumer or the exposing member on the section. Sections that share one consumer are one brace group. `.editorconfig` CA1515 sections are 96 (29 before this task, 176 after the widening that round 1 sent back). `web-spa.csproj` no longer suppresses CA1515.

## Depends on

- 565-001

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 908927d0-3611-440f-b8e3-dd70df36fcf2, max-turns 500, Done — 2026-12-03T07:33:18Z
- Evidence pass: captured `evidence/login-page.png` and `evidence/filter-bar.png` with playwright-cli against this worktree's isolated AppHost (web-server `http://localhost:42913`). Anonymous `/Login` shows Sign in with a passkey and Create account. The first passkey account (chip Member, Administrator role) sees the Filter toolbar on `/Admin/Feedback`. Ingress had already finished. The AppHost was stopped after the shots.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session ba46d721-e941-4528-8abc-36e31f772cbf, max-turns 500, Done — 2026-12-03T07:41:54Z
- Review oracle round 1: Claude Opus 5.5 (claude-opus-5-5), headless review node, effort 3, roster general, turn cap 200. Result: 3 open findings (M1 bug, M2 suggestion, M3 nit). A fix pass was requested. 2026-12-03
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0a137988-f66f-4f4f-a585-f641ba4a91ba, max-turns 200, artifacts general.md, merged.md — 2026-12-03T07:46:11Z
- Fix pass (implement-fix-2): reverted the internal-to-public widenings, named the consumer on each remaining CA1515 section, and collapsed the blank runs. 2026-12-03
- Review oracle round 2: Claude Opus 5.5 (claude-opus-5-5), headless review node, effort 3, roster general, turn cap 200. Result: M1, M2, and M3 fixed; 1 open finding (M4 nit). Fix pass requested. Artifacts in `review/round-2/` (general.md, merged.md). No gates run. 2026-12-03
- Fix pass (implement-fix-3): the `IWebServerApiService` CA1515 comment names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor. 2026-12-03
- Review oracle round 3: Claude Opus 5.5 (claude-opus-5-5), headless review node, effort 1, roster general, turn cap 80. Result: M4 fixed, no new findings. Disposition clean. Artifacts in `review/round-3/` (general.md, merged.md) and `review/disposition.md`. No gates run. 2026-12-03
- Installed ganda changed during this walk: was 11776 bytes 26ce29669d43fe67654f3f0798d82652ce4959cdef12fd5571a7ffd9da943217; now 11776 bytes bb7cc8b2a9085fb90036f838a4ae1dbb3d7e0f08cd165dd7188502718ef14f17
