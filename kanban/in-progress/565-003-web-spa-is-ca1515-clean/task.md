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

web-spa is an application that hides every CA1515 report behind one project `NoWarn`. A public type here means another assembly in this solution names it, or a framework requires the type to be public. I will list the reports, keep Blazor component partials public under one path opt-out (including a `.razor` file that has no code-behind, if those report), and sort the rest into: named by another assembly, required public by a named mechanism, or neither. The neither types become internal, and the project opt-out comes out. A public or protected member on a public component cannot expose an internal type, so that type stays public and the notes name that as its mechanism. If one mechanism covers most of the non-component reports and there is no narrow opt-out for that group, I stop after the counts and write the proposed opt-out shape in the notes.

Acceptance: the counts and mechanisms are in the notes; web-spa reports no CA1515 and has no project-wide opt-out; `./bin/dev build` finishes with 0 warnings and `./bin/dev template-smoke` passes; the SPA integration tests still pass.

## Checklist

- [x] Counts per bucket and the mechanisms are in the notes
- [x] web-spa reports no CA1515 with no project-wide opt-out
- [x] `dev build` 0 warnings; `dev template-smoke` passes
- [x] The SPA still runs: the web integration tests pass

## Results

web-spa no longer suppresses CA1515 for the project. 133 of the 539 reports are now internal. The other 406 stay public for the mechanisms in Notes. The existing InternalsVisibleTo friends are unchanged.

`LoginPage.razor` and `FilterBar.razor` changed only the accessibility of `GetSafeReturnUrl`, `OnSearchChanged`, and `OnSearchKeyDown`. Both pages still render.

- [evidence/login-page.png](evidence/login-page.png) route `/Login` principal anonymous look at the Sign in card, Sign in with a passkey, and Create account
- [evidence/filter-bar.png](evidence/filter-bar.png) route `/Admin/Feedback` principal administrator look at the Filter toolbar: search titles, status, kind, severity, and Show closed

Captured with playwright-cli against this worktree's isolated AppHost (web-server `http://localhost:42913`). Ingress had already finished; the SPA was served by web-server. The first passkey account (chip Member, Administrator role) opened Feedback review. No product file changed on this evidence pass, so the build, test, and audit gates were not run again.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test --project web-spa-integration-tests --no-build`, then `./bin/dev template-smoke`.

Expect: build exits 0 with no CA1515 warning; the integration suite reports 0 failed; template smoke prints SUCCEEDED.

Gates:

- `./bin/dev build` — passed, 0 warnings (113s)
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/state-access-source-generator-tests.cs --no-build` — passed, 3 succeeded, 0 failed. The file is not a standalone runfile (no JARIBU_MULTI guard); this command runs that class, and CI runs the project.
- `./bin/dev test --project web-spa-integration-tests --no-build` — passed, 728 succeeded, 0 failed. The project is not a standalone runfile; CI runs it.
- `./bin/dev template-smoke` — SUCCEEDED
- `ganda repo audit` — pass, 43 passed, 0 failed, 1 warning (vscode-window-icon, already present)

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

`BaseHandler` was internal, and the StateAccess generator emitted an internal partial. Integration tests name `ApiHandler`, which inherits it, so both the hand-written part and the generated partial are public. `ApiHandler.Publisher` was a protected field; once the class was public that is CA1051, so it is a get-only property. `DesignSystemPartLookup.Url` returns a relative route string. CA1055 is suppressed on that method with the same justification as `IStaticRoute`: Blazor hrefs are route strings, not `Uri` values.

InternalsVisibleTo was taken off web-spa while the consumers were compiled, so the compiler named every type another assembly uses. The five existing friend assemblies are restored. No new friend was added.

The project `NoWarn` for CA1515 is removed. What remains public is opted out per path, with the reason on the section. `.editorconfig` CA1515 sections are 176 (29 before this task). `web-spa.csproj` no longer suppresses CA1515.

## Depends on

- 565-001

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 908927d0-3611-440f-b8e3-dd70df36fcf2, max-turns 500, Done — 2026-12-03T07:33:18Z
- Evidence pass: captured `evidence/login-page.png` and `evidence/filter-bar.png` with playwright-cli against this worktree's isolated AppHost (web-server `http://localhost:42913`). Anonymous `/Login` shows Sign in with a passkey and Create account. The first passkey account (chip Member, Administrator role) sees the Filter toolbar on `/Admin/Feedback`. Ingress had already finished. The AppHost was stopped after the shots.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session ba46d721-e941-4528-8abc-36e31f772cbf, max-turns 500, Done — 2026-12-03T07:41:54Z
