#region Purpose
// In-proc SPA ServiceProvider for analytics pipeline tests: TimeWarp.State + TrackEventBehavior
// + a recording IWebServerApiService. No Aspire host.
#endregion

#region Design
// C-create (co-located Jaribu runfiles default): these facts substitute IWebServerApiService,
// which the closed-box AspireSpaTestApplication cannot do. TrackEventBehavior is compile-time
// on ClientPipeline. Recording is a singleton so SpaTestScope sees the same instance the
// TrackEvent handler resolves. Message-bar handlers record state and do not need a provider.
// JavaScript dispatch registers Web.Spa.Program.AllowJavaScriptDispatch (the production allow-list)
// so the Counter JS-dispatch facts resolve exactly what the browser would.
// AnalyticsSpaTestApplication: Fully qualified: TimeWarp.Architecture.Services is a global using only when the api template flag is on; IWebServerApiService is the BFF client and exists without api.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Features.Analytics;

internal sealed class AnalyticsSpaTestApplication : ISpaTestApplication, IDisposable
{
  public IServiceProvider ServiceProvider { get; }
  public RecordingWebServerApiService RecordingWebServerApiService { get; }

  public AnalyticsSpaTestApplication()
  {
    RecordingWebServerApiService = new RecordingWebServerApiService();
    ServiceCollection serviceCollection = new();

    serviceCollection.AddLogging();
    serviceCollection.AddWebSpaGeneratedMediator();
    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly
        ];
      }
    );
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddJavaScriptDispatch(TimeWarp.Architecture.Web.Spa.Program.AllowJavaScriptDispatch);

    serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(RecordingWebServerApiService);

    IJSRuntime fakeJsRuntime = FakeItEasy.A.Fake<IJSRuntime>();
    serviceCollection.AddScoped(_ => fakeJsRuntime);

    ServiceProvider = serviceCollection.BuildServiceProvider();
  }

  public void Dispose()
  {
    if (ServiceProvider is IDisposable disposable)
    {
      disposable.Dispose();
    }
  }
}
