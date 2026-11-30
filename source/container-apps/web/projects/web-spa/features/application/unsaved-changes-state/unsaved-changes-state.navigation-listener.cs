#region Purpose
// Asks before an in-app navigation when any edit form on the circuit is dirty.
#endregion

#region Design
// Task 542. Same activation as NotificationState.NavigationListener: Routes.razor @inject
// constructs one per circuit, the constructor registers the location-changing handler, and
// Dispose drops it. The handler reads AnyDirty. Clean allows the navigation. Dirty
// flushes paused form drafts, then dispatches OpenLeavePrompt and waits. Stay calls
// PreventNavigation. Leave does not. The flush writes the debounce tail before the
// question (task 544). A host without FormDraftSession skips the flush.
// An already-cancelled token opens nothing and still calls PreventNavigation. A token that
// cancels while the question is up abandons the wait, dispatches CancelLeavePrompt so the
// dialog unmounts, and calls PreventNavigation. A throw inside this method does the same:
// .NET 11 InvokeLocationChangingHandlerAsync swallows the exception and would otherwise
// continue. A throwing OpenLeavePrompt handler is rolled back by the state transaction and
// does not propagate, so a prompt that is not open after that dispatch is a failed open:
// abandon the wait and call PreventNavigation. The Jaribu host registers that throwing handler.
// There is no OnBeforeInternalNavigation on the shell NavigationLock, so this is the only
// in-app handler. Tests call HandleLocationChangingAsync with a LocationChangingContext.
// TestNavigationManager.NavigateToCore does not notify location-changing handlers.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using Microsoft.AspNetCore.Components.Routing;

partial class UnsavedChangesState
{
  public sealed class NavigationListener : IDisposable
  {
    private readonly NavigationManager NavigationManager;
    private readonly IStore Store;
    private readonly ILogger<NavigationListener> Logger;
    private readonly IServiceProvider Services;
    private readonly IDisposable Registration;

    public NavigationListener
    (
      NavigationManager navigationManager,
      IStore store,
      ILogger<NavigationListener> logger,
      IServiceProvider services
    )
    {
      ArgumentNullException.ThrowIfNull(navigationManager);
      ArgumentNullException.ThrowIfNull(store);
      ArgumentNullException.ThrowIfNull(logger);
      ArgumentNullException.ThrowIfNull(services);
      NavigationManager = navigationManager;
      Store = store;
      Logger = logger;
      Services = services;
      Registration = NavigationManager.RegisterLocationChangingHandler(HandleLocationChangingAsync);
    }

    /// <summary>Location-changing callback. Tests call this with a <see cref="LocationChangingContext"/>.</summary>
    public async ValueTask HandleLocationChangingAsync(LocationChangingContext context)
    {
      ArgumentNullException.ThrowIfNull(context);
      int promptId = 0;
      try
      {
        if (!Store.GetState<UnsavedChangesState>().AnyDirty)
        {
          return;
        }

        FormDraftSession? drafts = Services.GetService<FormDraftSession>();
        if (drafts is not null)
        {
          await drafts.FlushAsync(context.CancellationToken);
        }

        if (context.CancellationToken.IsCancellationRequested)
        {
          context.PreventNavigation();
          return;
        }

        promptId = LeavePromptSessions.Begin(Store);
        await Store.GetState<UnsavedChangesState>().OpenLeavePrompt(promptId);
        UnsavedChangesState opened = Store.GetState<UnsavedChangesState>();
        if (!opened.LeavePromptOpen || opened.LeavePromptId != promptId)
        {
          LeavePromptSessions.Abandon(Store, promptId);
          context.PreventNavigation();
          return;
        }

        await using CancellationTokenRegistration registration = context.CancellationToken.Register
        (
          () => LeavePromptSessions.Abandon(Store, promptId)
        );

        bool? answer = await LeavePromptSessions.Answer(Store, promptId);
        if (answer is null || context.CancellationToken.IsCancellationRequested)
        {
          await Store.GetState<UnsavedChangesState>().CancelLeavePrompt(promptId);
          context.PreventNavigation();
          return;
        }

        if (answer == false)
        {
          context.PreventNavigation();
        }
      }
      catch (Exception)
      {
        if (promptId != 0)
        {
          LeavePromptSessions.Abandon(Store, promptId);
          try
          {
            await Store.GetState<UnsavedChangesState>().CancelLeavePrompt(promptId);
          }
          catch (Exception cancelFailure)
          {
            Logger.LogDebug
            (
              cancelFailure,
              "Leave prompt {PromptId} could not be cleared after the prompt path failed.",
              promptId
            );
          }
        }

        context.PreventNavigation();
      }
    }

    public void Dispose()
    {
      Registration.Dispose();
    }
  }
}
