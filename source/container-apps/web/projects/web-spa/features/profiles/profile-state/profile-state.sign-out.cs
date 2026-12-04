#region Purpose
// SignOutActionSet: user-initiated sign-out through the TimeWarp.State pipeline (profile menu).
#endregion

#region Design
// UX rule: user actions dispatch state actions — they must not call Spa services that side-effect
// auth/navigation outside the pipeline (task 104-034 follow-up).
// Task 251: sign-out is a BROWSER request, identical in WebAssembly, Server and Auto:
//   1. When a form is dirty, Initialize UnsavedChangesState (handlers must not dispatch) and
//      re-render its subscribers, then wait until the shell lock has dropped beforeunload.
//      Sign-out discards those edits without asking. A beforeunload cancel cannot undo the
//      chrome reset below, and sign-out already drops agent drafts the same way (task 542
//      review M3). Then reset ProfileState, AuthorizationState, CredentialsState,
//      AgentLinksState, FeedbackState, and FormSuggestionState's agent drafts (signed-out
//      chrome for the instant before the page unloads, and no stale data if the navigation fails).
//      FormDraftState is not cleared in place: an Initialize() on the live object does not run
//      PersistentStatePostProcessor, so session storage would keep the previous JSON. Sign-out
//      discards a paused write, then awaits ClearDrafts, before the browser form POST.
//   2. SignOutJsModule: the browser fetches an antiforgery token and form-POSTs
//      SignOutBrowserSession.Path; the server ends the session (EndBrowserSession.Handler),
//      returns the expired identity-session Set-Cookie to the browser, and 303s to /Login.
// Why not the old IWebServerApiService POST + NotifySessionChanged + soft NavigateTo: under
// InteractiveServer that POST is a server→server self-call (cookie forwarded by
// IdentitySessionCookieForwardingHandler), so the cookie deletion landed on the HttpClient
// response, the hosted AuthenticationStateProvider was never re-evaluated, and the soft
// navigation kept the circuit's signed-in principal. The full navigation supersedes all three:
// the next page load authenticates from the browser's (now absent) cookie in every mode, so no
// provider notification is needed.
// Fallback: if the JS step throws (token fetch failed), forceLoad /Login — a real page load that
// shows whatever the browser cookie still says rather than a fake signed-out UI.
// Entra is a named BFF scheme, not a WASM MSAL session (RFC 219 D10) — no NavigateToLogout.
// AuthorizationState.Initialize is the same body as ClearCurrentUserActionSet — call via Store
// to avoid nested Action type references under TWA0009.
// Handler: CrossSliceReference sits on Handler, the innermost type. TWA0009 walks that type,
// so the attribute on outer ProfileState would not see the reference.
// SignOutAsync: JSDisconnectedException means the form submit already unloaded the page and
// dropped the circuit, so sign-out proceeds without a second navigation.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

using Microsoft.AspNetCore.Components;
using TimeWarp.Architecture.Features.AgentLinks;
#if postgres
using TimeWarp.Architecture.Features.Feedback;
#endif
using TimeWarp.Architecture.Features.Applications;
using TimeWarp.Architecture.Features.Authorization;
using TimeWarp.Architecture.Features.Identity;
using TimeWarp.Architecture.Services;

partial class ProfileState
{
  public static class SignOutActionSet
  {
    [CatalogAction
    (
      Description = "Sign the current user out of this browser session.",
      Visibility = ActionVisibility.Human
    )]
    [TrackAction]
    public sealed class Action : IBaseAction;

    [CrossSliceReference(typeof(AuthorizationState), "Sign-out resets role/permission cache with profile chrome (same Initialize as ClearCurrentUser).")]
    [CrossSliceReference(typeof(CredentialsState), "Sign-out clears credential list with profile chrome.")]
    [CrossSliceReference(typeof(AgentLinksState), "Sign-out clears agent-human links with profile chrome.")]
#if postgres
    [CrossSliceReference(typeof(FeedbackState), "Sign-out clears feedback receipts and the filer's list with profile chrome.")]
#endif
    [AllowActionSend("ClearDrafts must finish before the browser sign-out POST. A post-pipeline notification runs after this handler returns, and that POST drops the circuit before the post-processor can overwrite session storage.")]
    internal sealed class Handler : BaseHandler<Action>
    {
      private readonly IJSRuntime JsRuntime;
      private readonly NavigationManager NavigationManager;
      private readonly NavigationPromptGate PromptGate;
      private readonly Subscriptions Subscriptions;
      private readonly IServiceProvider Services;

      public Handler(
        IStore store,
        IJSRuntime jsRuntime,
        NavigationManager navigationManager,
        NavigationPromptGate promptGate,
        Subscriptions subscriptions,
        IServiceProvider services)
        : base(store)
      {
        JsRuntime = jsRuntime;
        NavigationManager = navigationManager;
        PromptGate = promptGate;
        Subscriptions = subscriptions;
        Services = services;
      }

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        UnsavedChangesState unsaved = Store.GetState<UnsavedChangesState>();
        bool discardEdits = unsaved.AnyDirty || unsaved.LeavePromptOpen;
        Task quiet = discardEdits ? PromptGate.WaitUntilQuietAsync() : Task.CompletedTask;
        if (discardEdits)
        {
          if (unsaved.LeavePromptId != 0)
          {
            LeavePromptSessions.Abandon(Store, unsaved.LeavePromptId);
          }

          unsaved.Initialize();
          Subscriptions.ReRenderSubscribers<UnsavedChangesState>();
        }

        await quiet;

        ProfileState.Initialize();
        Store.GetState<AuthorizationState>().Initialize();
        Store.GetState<CredentialsState>().Initialize();
        Store.GetState<AgentLinksState>().Initialize();
#if postgres
        Store.GetState<FeedbackState>().Initialize();
#endif
        Store.GetState<FormSuggestionState>().Initialize();
        FormDraftSession? drafts = Services.GetService<FormDraftSession>();
        if (drafts is not null)
        {
          await drafts.DiscardAsync();
        }

        await Store.GetState<FormDraftState>().ClearDrafts();

        try
        {
          await SignOutJsModule.SignOutAsync(JsRuntime, cancellationToken);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
          NavigationManager.NavigateTo(SignOutBrowserSession.RedirectPath, forceLoad: true);
        }
      }
    }
  }
}
