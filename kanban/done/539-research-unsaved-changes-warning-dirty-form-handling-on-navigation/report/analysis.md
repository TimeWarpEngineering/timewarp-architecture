# Analysis: unsaved-changes warning when a form is dirty

> [!WARNING]
> **Recommendations superseded by task 541 (`RFC: unsaved-changes guard and form drafts with TimeWarp.State`).**
> The editor inventory (F1) and `.NET 11` `RegisterLocationChangingHandler` / `NavigationLock` / `beforeunload` notes remain accurate reference, but the architectural recommendations below (non-State `IUnsavedChanges` service + raw `Changed` event, bypassing `TimeWarp.State` actions, omitting `RouteState.GoBack`'s pre-navigation `RouteStack.Pop()` bug and `TimeWarp.State.Plus` routing ownership, and proposing a bespoke `localStorage` `[SideEffectService]` instead of evaluating `TimeWarp.State` drafts and the already-registered `TimeWarp.State.Plus` persistence) are **not authoritative**. Follow task **541** (`rfc/rfc.md`) instead.

## Executive Summary

Edits live on the page, and the page is thrown away on navigation. Store state survives an in-app route change. The working copies do not: `UpdateProfile.Command`, `UpdateRole.Command`, permission and agent-scope sets, the feedback draft, and the API-key fields are fields on the page component. Nothing asks before `NavigationManager` commits the new URL.

One circuit-scoped guard covers every in-app move. A listener calls `NavigationManager.RegisterLocationChangingHandler` and, when any registered form is dirty, asks through the existing `IConfirmationService`: "You have unsaved changes. Leave without saving?" A single `NavigationLock` on `Routes` sets `ConfirmExternalNavigation` from that same dirty flag, which is the browser `beforeunload` prompt for tab close, reload, and external navigation. The browser picks the words for that prompt. Dirty means the working copy's JSON differs from the last loaded or saved snapshot, which `FormPrefillScope` already computes and which `EditContext.IsModified()` does not.

Do not auto-save these forms to the server. They are explicit saves with validators and, for settings, a concurrency token. A later task can keep a local draft of non-secret working copies so a confirmed leave is recoverable. Secret key fields are prompted and never stored.

## Scope

What gets lost today, and the smallest design that stops it, in this repo's Blazor SPA.

- In-app navigation: `RouteState.ChangeRoute` (TimeWarp.State.Plus 12.0.0-beta.20, the pin on this branch; the handler was read at commit `1200f765`, and `route-state.change-route.cs` is unchanged from 12.0.0-beta.19), `RouteLink`, the nav menu's `NavLink`s, Ctrl-K, and Ask's `navigate`.
- External navigation: `NavigateTo(..., forceLoad: true)` (sign-in, sign-out, passkey, Entra), other-origin links, reload, tab close, and the address bar.
- Edit forms and the other unsaved editors on those pages: profile, role create and edit, role permissions and agent scopes, principal roles and agent scopes, authentication settings, assistant name, xAI key policy, both xAI API-key fields, and the feedback filing form.
- The confirm path that already exists: `IConfirmationService` / `DialogConfirmationService`.
- Platform APIs on the .NET 11 docs surface: `RegisterLocationChangingHandler`, `NavigationLock`, `EditContext`, `beforeunload`.

Out of scope for this task: implementing any of that. The Ask composer is also out of this design. It lives on the shell panel, and task 538 already keeps an active turn across route changes.

## Methodology

- Read the SPA navigation path (`Routes.razor`, `RouteLink.razor`, `App.razor`), `RouteState.ChangeRoute` at TimeWarp.State commit `1200f765`, and `TestNavigationManager`. That handler text is what 12.0.0-beta.20 ships, and it is the same file as 12.0.0-beta.19. beta.20's other delta is Purpose comments in the JS modules.
- Read every `EditForm`, `FormPrefillScope`, and the permission / role draft editors that save with a button.
- Read `IConfirmationService` and `FormPrefillScope.IsDirty`.
- Read the .NET 11 navigation doc, `NavigationLock.cs`, and `NavigationLock.ts` on `dotnet/aspnetcore` `main`, and the FluentUI 5.1.0 XML docs for `EditContext` notifications.
- No product code, no running app, no screenshots. Nothing on a page changed.

## Findings

### F1. What is lost, and what already survives

`TimeWarp.State` is scoped to the circuit. An in-app route change does not clear it. `FormSuggestionState` keeps an agent draft across routes until the principal changes. Feedback attachments already sit in `FeedbackState.DraftAttachments`, so those bytes survive an in-app move and are lost on a full reload.

The user's own edits are fields on the page. The page unmounts, and the fields go with it. `FormPrefillScope` knows whether its model differs from the last snapshot, and it uses that only to ask before an agent draft replaces the edits. It does not tell navigation.

| Editor | Where the unsaved copy lives | Snapshot that means "saved" | Secret |
|---|---|---|---|
| Profile (`ProfileForm`) | page-local `UpdateProfile.Command` inside `FormPrefillScope` | `Command.From(Profile)` on load, Cancel, and successful Save | no |
| New role (`RoleForm`) | page-local `CreateRole.Command` inside `FormPrefillScope`. The property is get-only, and the page never replaces it | the empty command. That baseline is never reset, including after a successful create | no |
| Role name (`RoleEditForm`) | page-local `UpdateRole.Command` inside `FormPrefillScope` | `UpdateRole.Command.From(role)` on load, Cancel, and successful Save | no |
| Authentication (`AuthenticationForm`) | page-local command inside `FormPrefillScope` | the loaded site settings, replaced after a successful Save | no |
| Assistant name | page-local command inside `FormPrefillScope` | the loaded name | no |
| Ask API-key policy | page-local command inside `FormPrefillScope` | the loaded mode | no |
| Role permissions | `RoleDetailPage.PermissionDraft` | `role.Permissions` copied on load and after Save | no |
| Role agent scopes | `RoleDetailPage.ScopeDraft` | `role.AgentScopes` copied on load and after Save | no |
| Principal roles | `PrincipalDetailPage.RoleDraft` | the opened principal, recopied after Save | no |
| Principal agent scopes | `PrincipalDetailPage.ScopeDraft` | the opened principal, recopied after Save | no |
| Feedback filing | page-local `Draft` (kind, title, body, email-copy) | empty form after a successful file | no |
| Site xAI API key (`XaiApiKeyForm`) | page-local `Command.ApiKey`, cleared after a successful save | empty | yes |
| Profile xAI API key (`UserXaiApiKeyForm`) | page-local `KeyCommand`, cleared after a successful save | empty | yes |

`TodoItemForm` is an empty skeleton with no fields. The design-system samples are not user data.

A failed save already keeps the working copy (`RoleEditForm` rebinds only when the snapshot's id matches; assistant and authentication keep the draft when the save fails). The hole is leaving the page, not a failed POST.

`RoleForm` is the only editor that sequences `ChangeRoute` after a successful save. `HandleValidSubmit` dispatches `CreateRole` and, when `LastCreatedRoleId` changed, `ChangeRoute` to the new role's page. The command object is still the one constructed with the page, so `FormPrefillScope` is still comparing against the empty command. The name and description that were just saved are dirty when a location-changing handler runs. Follow-up 1, as first written, would ask "Leave without saving?" for a create that already succeeded. A failed create stays on the form, and that copy stays dirty. Every other editor in this table stays on the page after save and replaces its snapshot, or it does not navigate from the save handler.

### F2. Every in-app move goes through `NavigationManager`

`RouteState.ChangeRoute` (TimeWarp.State.Plus) resolves `newRoute` with `ToAbsoluteUri`, and calls `NavigationManager.NavigateTo` only when that absolute URI differs from `NavigationManager.Uri`. The public `NavigateTo` is void. The handler returns as soon as it has called it. The platform still runs location-changing handlers before it commits the history entry; a handler may await.

Callers that reach that method:

- `RouteLink` prevents the browser click and dispatches `ChangeRoute`. Middle-click and the context menu use the `href` and open another tab. The original tab keeps the form, so there is nothing to confirm.
- Ctrl-K (`command-palette-runner.cs`) and Ask `navigate` dispatch `ChangeRoute`.
- The nav menu's `NavLink`s are the TWA0050 exemption. They are intercepted by the Blazor router, which calls `NavigateTo` on the same `NavigationManager`. A location-changing handler sees them.
- `forceLoad: true` (passkey, Entra challenge, sign-out fallback, post-sign-in return) is an external navigation. Location-changing handlers do not run. `beforeunload` does, when a lock has asked for it.

`NotificationState.NavigationListener` subscribes to `LocationChanged`, which fires after the URL has changed. That is too late to cancel. `Routes.razor` constructs that listener with `@inject`, once per circuit. `App.razor` renders `<Routes @rendermode=RenderMode />`, so the router and anything beside it run in the interactive circuit (Server, WebAssembly, or Auto).

`TestNavigationManager.NavigateToCore` assigns `Uri` and raises `LocationChanged`. It does not call `NotifyLocationChangingAsync`. A headless `ChangeRoute` will not exercise a guard. Tests invoke the handler, or a test double that calls `NotifyLocationChangingAsync`, directly.

### F3. Hooking `RegisterLocationChangingHandler` and `NavigationLock`

`RegisterLocationChangingHandler` registers a `Func<LocationChangingContext, ValueTask>`. The context carries `TargetLocation`, `HistoryEntryState`, `IsNavigationIntercepted`, a `CancellationToken`, and `PreventNavigation()`. From the .NET 11 navigation doc:

- Handlers run for internal navigations only: `NavigateTo` inside the app, intercepted links, and the browser back and forward buttons.
- Every handler registered in the circuit runs, in parallel. Any one of them may prevent the navigation.
- A newer navigation cancels the earlier handlers' tokens. Rapid back-button or link clicks collapse to the last request.
- While any handler is registered, the platform reverts the navigation and replays it if no handler prevents it.
- The handler must be disposed, or it lives for the circuit.
- The doc says not to do DOM cleanup through JS interop inside the handler.

`NavigationLock` is the component wrapper (`Microsoft.AspNetCore.Components.Web`, `NavigationLock.cs` on `main`):

- `OnBeforeInternalNavigation` registers the handler above, from `OnAfterRenderAsync`, and unregisters it when the callback is cleared or the component is disposed.
- `ConfirmExternalNavigation` calls the JS module `enableNavigationPrompt` / `disableNavigationPrompt`. The module adds one `beforeunload` listener for the first lock id and removes it when the last id is gone. The listener sets `event.preventDefault()` and `event.returnValue = true`. It does not set a message.
- External navigations never enter the C# handler. The doc states why: `beforeunload` has to return synchronously, so an async .NET call cannot answer it.

One lock, on `Routes`, for the life of the circuit. A lock per form would register a handler per form, and parallel handlers would each open a dialog. `OnBeforeInternalNavigation` on a component method that calls `IConfirmationService` or `IJSRuntime` is TWA0026: both are side effects, and component members cannot call them. The in-app question belongs in a service the component only constructs, the same shape as `NavigationListener`. The component's only job is to bind `ConfirmExternalNavigation` to the dirty flag and re-render when the flag changes. `NavigationLock` itself performs the JS.

`ChangeRoute` does not await `NavigateTo`, so the store lock is not held across the dialog. The listener calls `IConfirmationService` directly. A store action for the question would be a second confirm path, and it would need `[CommandPaletteOptOut]`. The existing confirmations (clear API key, apply agent draft) already show a FluentUI message box from a handler while the circuit is busy, so the dialog can render with a handler outstanding.

### F4. Dirty state, `EditContext`, and our forms

`EditForm` cascades an `EditContext`. FluentUI 5.1.0 integrates with it: `FluentInputImmediateBase` (text input, text area) documents that integration, and `FluentListBase.NotifyValidationFieldChanged` (select, combobox) notifies the context when the selection changes. `EditContext.IsModified()` is then true. It stays true after the user types the original value back. `MarkAsUnmodified()` clears the flag and does not remember the saved values. `PermissionTree` and the principal checkbox lists are not inputs in an `EditForm`, so they never notify an `EditContext`.

`FormPrefillScope` already has the predicate we want. It stores `ContractSerializationDefaults` JSON of the model when the model reference changes or `Ready` turns true. Profile, role edit, authentication, assistant name, and the key-policy form assign a new command on load, Cancel, and a successful save. `RoleForm` does not: its command is one object for the life of the page, so a successful create leaves the empty-command baseline in place (F1). `IsDirty()` is `Snapshot(Model) != BaselineJson`. Typing back to the saved value is clean. An agent draft applied onto the model stays dirty until Save, because Apply does not move the baseline. That matches "edited versus pristine, reset after a save" for every form that replaces its command. `RoleForm`'s create never moves the baseline (F1).

The scope today computes that only while an agent draft is waiting, and the `EditContext` is cascaded into the `EditForm`, which is a child of the scope. The scope still re-renders with the page on each keystroke, because the page owns the command the input mutates. Comparing the snapshot when the scope renders, and calling a registry only when the boolean flips, publishes dirty without reading `IsModified`.

Editors that are not in a `FormPrefillScope` report the same way: the page compares its draft set or its field to the last copied snapshot and calls the registry. The two key fields are dirty when the password is non-empty.

`EditContext` stays the validation context (`FluentValidator`, `ValidationMessage`). Dirty is a separate question.

### F5. FluentUI confirm versus `beforeunload`

`DialogConfirmationService` calls `IDialogService.ShowMessageBoxAsync`. `MainLayout` renders `FluentUIRequiredFeatures`, and the existing confirms already use that dialog. The service sets `PrimaryShortCut` to empty and `SecondaryShortCut` to `"Escape"`, so Enter does not confirm and Escape cancels. `ConfirmAsync` returns true only when the result is not cancelled. It checks the caller's `CancellationToken` before the dialog is shown, and it does not pass the token into `ShowMessageBoxAsync`.

| | In-app (`IConfirmationService`) | External (`NavigationLock.ConfirmExternalNavigation`) |
|---|---|---|
| When | internal `NavigateTo`, intercepted links, back and forward | tab close, reload, address bar, other-origin link, `forceLoad: true` |
| Copy | title `Unsaved changes`, message `You have unsaved changes. Leave without saving?`, confirm `Leave`, cancel `Stay` | the browser's own sentence. Chrome uses a variant of "Leave site? Changes you made may not be saved." The string in `returnValue` is ignored |
| Keys | Escape stays. Enter does not leave | the browser's buttons |
| Async | yes, and the navigation waits | no. The event must return synchronously |
| User gesture | none beyond the click that started navigation | the doc requires a prior interaction before the address-bar prompt is shown. Editing the form is that interaction |
| Who speaks | our dialog, one at a time | the browser, and only if at least one lock id is registered |

Map the service so the destructive choice is the confirm label: `Leave` is primary, `Stay` is secondary. True means the navigation continues. False means `PreventNavigation()`.

A second click while the dialog is open cancels the first handler and starts another. As `ConfirmAsync` stands, the first dialog stays up and a second one opens. The guard has to treat a cancelled token as "this question is over" and not open another dialog for a context that is already cancelled. That is a small extension of the confirm call, owned by the follow-up that builds the guard.

### F6. Where auto-save and drafts fit

Server auto-save does not fit these forms. Profile, role, authentication, assistant name, and the key policy are explicit commands with validators. Authentication and the assistant and key-policy commands carry a `Version` and return 409 on a stale token. A keystroke PUT would publish a half-edited policy and race that token. Feedback is a submit-once filing, not a document that updates. The two API-key fields are secrets: they are cleared from the page after a successful save, and state does not keep them (`ProfilePage` says the draft key is page-local and state never stores it).

Local drafts fit the non-secret rows in F1, and they are how a confirmed leave stops being data loss. The shape is the one `FormSuggestionState` already uses: one JSON blob per form key, dropped when the principal changes, restored when that page loads and its server snapshot matches the baseline the draft was taken from. `sessionStorage` dies with the tab, so it does not cover a new visit. `localStorage` does. Either one is a JS write, which TWA0026 forbids from a component; a handler or a `[SideEffectService]` does the write, the same way the shell nav and the passkey soft-prompt already write storage.

A local draft does not make the form pristine. The server record is unchanged, so the leave question still applies. What the draft changes is the cost of answering Leave: the next visit can offer the draft back. Until a form restores a draft, the prompt is the only protection. After it does, the prompt is still right, and it is rare only in the sense that Leave is recoverable. Skipping the prompt because a local draft exists would hide an unsaved server record. Do not skip it.

Server drafts fit feedback's attachment list, which is already uploaded before submit. Extending that to title and body would be a new contract. A local draft of the filing text covers reload without one. Do not add a server draft for the settings forms.

## Recommendations

Ship the guard first, then teach the editors that are not in `FormPrefillScope` to report, then add local drafts for the non-secret copies. Three proposed tasks, in that order. None of them is filed.

### Follow-up 1 — shell guard and `FormPrefillScope` (do this first)

**Title:** Ask before leaving a dirty form, and prompt the browser on external navigation

**Description.** Add one circuit-scoped registry and one location-changing listener. `FormPrefillScope` reports its existing snapshot comparison. `Routes` hosts one `NavigationLock` whose `ConfirmExternalNavigation` follows the registry.

**Requirements**

1. `IUnsavedChanges` is a plain scoped service, not `[SideEffectService]`, so a component may call it. `Report(string key, bool dirty)` and `AnyDirty`. A `Changed` event fires only when `AnyDirty` flips. `Report` on dispose clears that key.
2. `UnsavedNavigationListener` is constructed by `@inject` on `Routes`, like `NotificationState.NavigationListener`. Its constructor calls `RegisterLocationChangingHandler`. When `AnyDirty` is false it returns. Otherwise it calls `IConfirmationService.ConfirmAsync("Unsaved changes", "You have unsaved changes. Leave without saving?", "Leave", "Stay", context.CancellationToken)`. False, or a cancelled token, calls `PreventNavigation()`. It does not dispatch a store action.
3. A cancelled token must not leave the message box up for a dead navigation, and a second handler must not open a second box. Extend the confirm path the listener uses so the token dismisses the box. Keep Enter from confirming and Escape as Stay.
4. A small component on `Routes` renders `<NavigationLock ConfirmExternalNavigation="@changes.AnyDirty" />` and re-renders on `Changed`. It has no `OnBeforeInternalNavigation`. It does not call JS.
5. `FormPrefillScope` reports under `FormSuggestionState.KeyFor(typeof(TSubmit))` whenever its snapshot comparison flips, including when no agent draft is waiting. A new model reference or `Ready` turning true reports clean until the next edit. Apply of an agent draft leaves it dirty. `RoleForm`'s successful create does neither, so this rule alone leaves that form dirty (requirement 7).
6. Tests are Jaribu and call the handler with a `LocationChangingContext`. `TestNavigationManager` stays as it is. Clean allows; dirty and Stay prevents; dirty and Leave allows; a cancelled token prevents and does not require a click. A `FormPrefillScope` render test covers report-on-edit and report-clean after the model is replaced.
7. A form that navigates after a successful save reports clean before that navigation, and the clean report is still true when the listener runs. `RoleForm` is the only editor that does this today. `CreateRole.Command` is get-only and is never replaced, `HandleValidSubmit` dispatches `ChangeRoute` to the new role as soon as `LastCreatedRoleId` changes, and requirement 5's new-reference or `Ready` path does not run, so the baseline stays the empty command. The page replaces or rebaselines the model, or it clears the key on `IUnsavedChanges` in a way `FormPrefillScope` will not report dirty again before the listener runs. A failed create does not clear. A Jaribu case covers a successful save followed by navigation: the handler sees a clean registry and allows without a confirm.

**Out of scope:** the editors in follow-up 2, storage, server drafts, changing `TestNavigationManager`.

**Depends on:** nothing.

### Follow-up 2 — editors `FormPrefillScope` does not cover

**Title:** Role, principal, feedback, and API-key editors report dirty to the unsaved-changes guard

**Description.** Follow-up 1 covers the six `FormPrefillScope` forms. The other unsaved copies in F1 still vanish. Each reports to `IUnsavedChanges` against the snapshot it already copies on load and after a successful save.

**Requirements**

1. `RoleDetailPage` reports permissions and agent scopes as two keys. Dirty when the set differs from the last `Copy*FromSnapshot`.
2. `PrincipalDetailPage` reports roles and agent scopes as two keys, same rule.
3. `FeedbackListPage` reports the filing form dirty when kind, title, body, or email-copy differ from the empty draft. Attachment rows already live in `FeedbackState`; they do not by themselves mark this form dirty.
4. `AiPage`'s `XaiApiKeyForm` and `ProfilePage`'s `UserXaiApiKeyForm` report dirty when the password field is non-empty, and clean after a successful save clears it. Nothing writes the key anywhere.
5. Each key is cleared when the page is disposed. Tests dispatch no navigation; they assert `Report` against a fake registry after an edit, a successful save, and dispose.

**Out of scope:** local or server drafts, the shell listener.

**Depends on:** follow-up 1.

### Follow-up 3 — local drafts for non-secret copies

**Title:** Restore a non-secret form draft after a reload, and still ask before leave

**Description.** A confirmed leave or a reload drops the working copies in F1. Persist a local draft for the non-secret rows so the next visit can put it back. The leave prompt stays, because the server record is still unchanged.

**Requirements**

1. One draft per `IUnsavedChanges` key, JSON of the working copy, in `localStorage`, written from a handler or a `[SideEffectService]` (TWA0026). Key the storage entry by principal id and form key. A principal change deletes that principal's drafts. Sign-out deletes them.
2. On load, if the page's server snapshot still equals the baseline stored with the draft, copy the draft onto the working copy and leave the form dirty. If the server snapshot has moved, drop the draft.
3. Never persist `XaiApiKeyForm` or `UserXaiApiKeyForm`.
4. Do not skip the leave prompt because a draft exists.
5. No server draft and no auto-save command for profile, role, authentication, assistant name, or key policy.

**Out of scope:** a server-side draft of feedback title and body. File that only if local restore is not enough.

**Depends on:** follow-up 1 and follow-up 2.

## References

- ASP.NET Core Blazor navigation (.NET 11), "Handle/prevent location changes" and `NavigationLock`: https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/navigation?view=aspnetcore-11.0
- `NavigationLock.cs`: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web/src/Routing/NavigationLock.cs
- `NavigationLock.ts` (`beforeunload`, `returnValue = true`): https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/NavigationLock.ts
- `Window` `beforeunload` (custom text ignored, user-gesture requirement): https://developer.mozilla.org/en-US/docs/Web/API/Window/beforeunload_event
- `EditContext.IsModified`: https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.forms.editcontext.ismodified?view=aspnetcore-11.0
- `RouteState.ChangeRoute`: https://github.com/TimeWarpEngineering/timewarp-state/blob/1200f765d5c3124a49e921ac19e57ce27e157eb0/source/timewarp-state-plus/features/routing/route-state/route-state.change-route.cs
- This repo: `source/container-apps/web/projects/web-spa/components/Routes.razor`, `components/RouteLink.razor`, `components/layouts/MainLayout.razor`, `services/confirmation-service.cs`, `features/application/components/FormPrefillScope.razor`, `source/container-apps/web/projects/web-server/components/App.razor`, `tests/container-apps/web/web-spa-integration-tests/infrastructure/test-navigation-manager.cs`
- FluentUI Blazor 5.1.0 XML docs: `FluentInputImmediateBase`, `FluentListBase.NotifyValidationFieldChanged` (package `Microsoft.FluentUI.AspNetCore.Components` 5.1.0)
