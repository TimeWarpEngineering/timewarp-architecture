#region Purpose
// Report the result of one generated state dispatch to its caller.
#endregion

#region Design
// Generated action methods return Task. Carry a receipt down that async flow, outside the
// transactional store. A swallowed exception leaves Failed, even after an earlier success.
// The matching handler takes the receipt on entry so nested actions cannot complete it.
// A receipt holds only an outcome, never the request or a secret from the form.
#endregion

namespace TimeWarp.Architecture.Features;

internal enum ApiOutcome
{
  Failed,
  Skipped,
  Succeeded
}

internal sealed class ApiDispatch<TAction> where TAction : IBaseAction
{
  private static readonly AsyncLocal<ApiDispatch<TAction>?> DispatchAsyncLocal = new();

  public ApiOutcome ApiOutcome { get; set; } = ApiOutcome.Failed;

  public static async Task<ApiOutcome> Run(Func<Task> dispatch)
  {
    ApiDispatch<TAction>? previousApiDispatch = DispatchAsyncLocal.Value;
    ApiDispatch<TAction> apiDispatch = new();
    DispatchAsyncLocal.Value = apiDispatch;
    try
    {
      await dispatch();
      return apiDispatch.ApiOutcome;
    }
    finally
    {
      DispatchAsyncLocal.Value = previousApiDispatch;
    }
  }

  public static ApiDispatch<TAction>? Take()
  {
    ApiDispatch<TAction>? apiDispatch = DispatchAsyncLocal.Value;
    DispatchAsyncLocal.Value = null;
    return apiDispatch;
  }
}
