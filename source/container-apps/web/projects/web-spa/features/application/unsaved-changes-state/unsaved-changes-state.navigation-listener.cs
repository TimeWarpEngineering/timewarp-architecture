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

partial class UnsavedChangesState
{
  public sealed class NavigationListener : IDisposable
  {
    private readonly NavigationManager NavigationManager;
    private readonly IStore Store;
    private readonly ILogger<NavigationListener> Logger;
    private readonly IServiceProvider ServicesServiceProvider;
    private readonly IDisposable RegistrationDisposable;

    public NavigationListener
    (
      NavigationManager navigationManager,
      IStore store,
      ILogger<NavigationListener> logger,
      IServiceProvider serviceProvider
    )
    {
      ArgumentNullException.ThrowIfNull(navigationManager);
      ArgumentNullException.ThrowIfNull(store);
      ArgumentNullException.ThrowIfNull(logger);
      ArgumentNullException.ThrowIfNull(serviceProvider);
      NavigationManager = navigationManager;
      Store = store;
      Logger = logger;
      ServicesServiceProvider = serviceProvider;
      RegistrationDisposable = NavigationManager.RegisterLocationChangingHandler(HandleLocationChangingAsync);
    }

    public async ValueTask HandleLocationChangingAsync(LocationChangingContext locationChangingContext)
    {
      ArgumentNullException.ThrowIfNull(locationChangingContext);
      int promptId = 0;
      try
      {
        if (!Store.GetState<UnsavedChangesState>().AnyDirty)
        {
          return;
        }

        FormDraftSession? formDraftSession = ServicesServiceProvider.GetService<FormDraftSession>();
        if (formDraftSession is not null)
        {
          await formDraftSession.FlushAsync(locationChangingContext.CancellationToken);
        }

        if (locationChangingContext.CancellationToken.IsCancellationRequested)
        {
          locationChangingContext.PreventNavigation();
          return;
        }

        promptId = LeavePromptSessions.Begin(Store);
        await Store.GetState<UnsavedChangesState>().OpenLeavePrompt(promptId);
        UnsavedChangesState openedUnsavedChangesState = Store.GetState<UnsavedChangesState>();
        if (!openedUnsavedChangesState.LeavePromptOpen || openedUnsavedChangesState.LeavePromptId != promptId)
        {
          LeavePromptSessions.Abandon(Store, promptId);
          locationChangingContext.PreventNavigation();
          return;
        }

        await using CancellationTokenRegistration cancellationTokenRegistration = locationChangingContext.CancellationToken.Register
        (
          () => LeavePromptSessions.Abandon(Store, promptId)
        );

        bool? answer = await LeavePromptSessions.Answer(Store, promptId);
        if (answer is null || locationChangingContext.CancellationToken.IsCancellationRequested)
        {
          await Store.GetState<UnsavedChangesState>().CancelLeavePrompt(promptId);
          locationChangingContext.PreventNavigation();
          return;
        }

        if (answer == false)
        {
          locationChangingContext.PreventNavigation();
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
          catch (Exception cancelFailureException)
          {
            Logger.LogDebug
            (
              cancelFailureException,
              "Leave prompt {PromptId} could not be cleared after the prompt path failed.",
              promptId
            );
          }
        }

        locationChangingContext.PreventNavigation();
      }
    }

    public void Dispose()
    {
      RegistrationDisposable.Dispose();
    }
  }
}
