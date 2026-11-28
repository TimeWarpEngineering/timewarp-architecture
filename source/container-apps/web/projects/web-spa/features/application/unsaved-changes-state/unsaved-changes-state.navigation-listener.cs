#region Purpose
// Asks before an in-app navigation when any edit form on the circuit is dirty.
#endregion

#region Design
// Task 542. Same activation as NotificationState.NavigationListener: Routes.razor @inject
// constructs one per circuit, the constructor registers the location-changing handler, and
// Dispose drops it. The handler reads AnyDirty. Clean allows the navigation. Dirty
// dispatches OpenLeavePrompt and waits. Stay calls PreventNavigation. Leave does not.
// An already-cancelled token opens nothing and still calls PreventNavigation. A token that
// cancels while the question is up abandons the wait, dispatches CancelLeavePrompt so the
// dialog unmounts, and calls PreventNavigation. A throw inside this method does the same:
// .NET 11 InvokeLocationChangingHandlerAsync swallows the exception and would otherwise
// continue. FailNextPrompt is how the Jaribu test throws inside this method.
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
    private readonly IDisposable Registration;
    private Exception? NextFault;

    public NavigationListener
    (
      NavigationManager navigationManager,
      IStore store,
      ILogger<NavigationListener> logger
    )
    {
      ArgumentNullException.ThrowIfNull(navigationManager);
      ArgumentNullException.ThrowIfNull(store);
      ArgumentNullException.ThrowIfNull(logger);
      NavigationManager = navigationManager;
      Store = store;
      Logger = logger;
      Registration = NavigationManager.RegisterLocationChangingHandler(HandleLocationChangingAsync);
    }

    /// <summary>The next dirty location change throws <paramref name="exception"/> inside the prompt path.</summary>
    internal void FailNextPrompt(Exception exception)
    {
      ArgumentNullException.ThrowIfNull(exception);
      NextFault = exception;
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

        if (context.CancellationToken.IsCancellationRequested)
        {
          context.PreventNavigation();
          return;
        }

        if (NextFault is not null)
        {
          Exception fault = NextFault;
          NextFault = null;
          throw fault;
        }

        promptId = LeavePromptSessions.Begin(Store);
        await Store.GetState<UnsavedChangesState>().OpenLeavePrompt(promptId);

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
