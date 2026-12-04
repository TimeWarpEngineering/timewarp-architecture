#region Purpose
// AnalyticsState.Clone identity and value semantics under an in-proc SPA test host.
#endregion

#region Design
// C-create AnalyticsSpaTestApplication: clone does not need a live BFF. CorrelationId is
// state data and must round-trip; Guid is clone identity and must differ.
#endregion

namespace AnalyticsState_;

[TestTag("Integration")]
internal class Clone_Should
{
  private static AnalyticsSpaTestApplication? AnalyticsSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Clone_Should>();

  public static Task SetupOnce()
  {
    AnalyticsSpaTestApplication = new AnalyticsSpaTestApplication();
    return Task.CompletedTask;
  }

  public static Task CleanUpOnce()
  {
    AnalyticsSpaTestApplication?.Dispose();
    AnalyticsSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Clone()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    AnalyticsState analyticsState = spaTestScope.Store.GetState<AnalyticsState>();
    Guid correlationId = Guid.NewGuid();
    analyticsState.Initialize(correlationId);

    AnalyticsState cloneAnalyticsState = analyticsState.Clone()!;

    analyticsState.ShouldNotBeSameAs(cloneAnalyticsState);
    analyticsState.CorrelationId.ShouldBe(cloneAnalyticsState.CorrelationId);
    analyticsState.Guid.ShouldNotBe(cloneAnalyticsState.Guid);
    return Task.CompletedTask;
  }
}
