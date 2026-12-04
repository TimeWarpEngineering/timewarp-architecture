#region Purpose
// Counter JS-dispatch demo: the page's JavaScript onclick → Spa.Counter → timeWarpState.DispatchRequest
// path names a real action and changes the store count.
#endregion

#region Design
// CounterPage no longer round-trips through a C# handler and IJSRuntime (TWA0026); the
// button's JavaScript onclick calls Spa.Counter.DispatchIncrementCountAction (counter.ts), which
// dispatches by wire name through TimeWarp.State's JsonRequestHandler.Handle — the [JSInvokable]
// that timeWarpState.DispatchRequest calls. JavaScript dispatch is opt-in since State 12.0.0-beta.8
// the name is the IncrementCounterActionSet.JavaScriptAlias that
// Web.Spa.Program.AllowJavaScriptDispatch allows. No browser here (workers never start an AppHost),
// so the test pins the agreements a browser run would exercise:
// 1. CounterPage.razor's onclick names a function counter.ts exports;
// 2. the action name and payload in counter.ts, fed to JsonRequestHandler.Handle exactly as the
// JS sends them, resolve through the production allow-list and add 7 to CounterState.Count;
// 3. a name the allow-list does not hold is rejected and the count is unchanged.
// Sources are read from the repo so renaming the action, the export or the payload field fails here.
// C-create AnalyticsSpaTestApplication (host-free ServiceProvider, fake IJSRuntime) — JsonRequestHandler
// resolves from DI exactly as in the browser, and no AppHost or HostGraph boots.
#endregion

namespace CounterState_;

using static TimeWarp.Architecture.Features.Counters.CounterState;

[TestTag("Integration")]
internal partial class JsDispatch_Should
{
  private static AnalyticsSpaTestApplication? AnalyticsSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<JsDispatch_Should>();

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

  public static Task CounterPage_Button_Call_A_Counter_Ts_Export()
  {
    string page = File.ReadAllText(Path.Combine(WebSpaDirectory(), "features", "counter", "pages", "CounterPage.razor"));
    string counterTs = File.ReadAllText(Path.Combine(WebSpaDirectory(), "source", "features", "counter.ts"));

    Match onclickMatch = OnclickPattern().Match(page);
    onclickMatch.Success.ShouldBeTrue("CounterPage.razor should carry a JavaScript onclick=\"Spa.Counter.<Export>()\" button");
    page.ShouldNotContain("@inject IJSRuntime");
    page.ShouldNotContain("InvokeVoidAsync");
    counterTs.ShouldContain($"{onclickMatch.Groups["export"].Value}: () =>");
    return Task.CompletedTask;
  }

  public static async Task Increment_Count_By_Seven_When_Dispatched_As_Counter_Ts_Does()
  {
    string counterTs = File.ReadAllText(Path.Combine(WebSpaDirectory(), "source", "features", "counter.ts"));
    Match actionNameMatch = ActionNamePattern().Match(counterTs);
    actionNameMatch.Success.ShouldBeTrue("counter.ts should declare IncrementCountActionName");
    Match dispatchMatch = DispatchPattern().Match(counterTs);
    dispatchMatch.Success.ShouldBeTrue("counter.ts should call timeWarpState.DispatchRequest(IncrementCountActionName, { amount: N })");

    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 3);
    JsonRequestHandler jsonRequestHandler = spaTestScope.ServiceProvider.GetRequiredService<JsonRequestHandler>();

    await jsonRequestHandler.Handle(actionNameMatch.Groups["name"].Value, $"{{\"amount\":{dispatchMatch.Groups["amount"].Value}}}");

    actionNameMatch.Groups["name"].Value.ShouldBe(IncrementCounterActionSet.JavaScriptAlias);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  [Input("System.Object, System.Private.CoreLib")]
  [Input("Counter.Decrement")]
  [Input("TimeWarp.Architecture.Features.Counters.CounterState+ThrowExceptionActionSet+Action, Web.Spa")]
  public static async Task Reject_A_Name_Not_Allowed_And_Leave_The_Count_Unchanged(string requestTypeName)
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 3);
    JsonRequestHandler jsonRequestHandler = spaTestScope.ServiceProvider.GetRequiredService<JsonRequestHandler>();

    await Should.ThrowAsync<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(requestTypeName, "{\"amount\":7}"));

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(3);
  }

  private static string WebSpaDirectory()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source", "Directory.Build.props")))
      {
        return Path.Combine(directoryInfo.FullName, "source", "container-apps", "web", "projects", "web-spa");
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }

  [GeneratedRegex("""onclick="Spa\.Counter\.(?<export>\w+)\(\)""")]
  private static partial Regex OnclickPattern();

  [GeneratedRegex("""IncrementCountActionName\s*=\s*"(?<name>[^"]+)";""")]
  private static partial Regex ActionNamePattern();

  [GeneratedRegex("""DispatchRequest\(IncrementCountActionName,\s*\{\s*amount:\s*(?<amount>-?\d+)\s*\}\)""")]
  private static partial Regex DispatchPattern();
}
