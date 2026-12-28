#region Purpose
// Builds and starts a generic ASP.NET test host and strips user-secrets so a developer machine
// cannot change the run.
#endregion

#region Design
// Hermeticity: after CreateBuilder, this host UNCONDITIONALLY strips every
// user-secrets JsonConfigurationSource (Path == "secrets.json") from the configuration before the
// app reads it. WebApplicationHost builds every integration-test host as EnvironmentName=Development
// with ApplicationName=Web.Server, which otherwise loads the DEVELOPER's Web.Server user secrets into
// the test process — so a machine-local secret (e.g. WebAuthnOptions:AllowedRpIds pinning a personal
// share hostname) would silently alter test outcomes. Stripping the secrets.json sources makes tests
// depend only on committed appsettings + the test project's own appsettings, never on whatever the
// developer has in user secrets. Environment variables are deliberately LEFT intact (CI supplies
// secrets that way); only the user-secrets file source is removed. The WebAuthnOptions binding test
// pins this by asserting no configuration source path ends with secrets.json.
// ContentRootPath (set per-host by each Test*ServerApplication) now always
// resolves to that host's OWN real project directory — never a shared/flattened consumer output
// dir, which used to collide when a consumer transitively referenced more than one hosted server
// project (each ships an appsettings.json at the same relative path; last-copied wins, silently
// dropping the other host's config). Only appsettings.<assembly>.test.json in the test output
// can override that server's settings. Insert it after the environment-specific JSON so the
// builder's environment variables and command-line arguments retain their normal precedence.
// ConfigurationOverrides is an in-memory source added last, so a host can supply what
// Aspire injects as environment variables in a real deployment — e.g. the Services:* endpoints
// service discovery resolves named HttpClients from.
// The constructor enters ValidatorOptionsGuard before CreateBuilder (so before
// TProgram.ConfigureServices / ConfigureMiddleware / ConfigureEndpoints, which overwrite the static
// FluentValidation resolvers) and leaves it when the host is gone: in DisposeAsyncCore, or in the
// constructor's catch when any step of building or starting fails. The guard is ref-counted across
// every host type, so the pre-host resolvers come back when the last live host goes, and a validator
// test after a host test in one aggregator process sees PascalCase PropertyName again.
// WebApplicationHost: Iterate backwards because the host mutates the configuration source list in place.
// WebApplicationHost: Register ApplicationStarted BEFORE RunAsync — a failed host disposes the ServiceProvider.
#endregion

namespace TimeWarp.Architecture.Testing;

public class WebApplicationHost<TProgram> : IAsyncDisposable
  where TProgram : IAspNetProgram
{
  public bool Started;
  private bool Disposed;
  private readonly WebApplication WebApplication;
  public readonly string[] Urls;

  public IServiceProvider ServiceProvider { get; }
  public IConfiguration Configuration { get; }

  public WebApplicationHost
  (
    string[] urls,
    WebApplicationOptions webApplicationOptions,
    Action<IServiceCollection>? configureServicesDelegate = null,
    IReadOnlyDictionary<string, string?>? configurationOverrides = null
  )
  {
    Urls = urls;
    ValidatorOptionsGuard.Enter();
    try
    {
      WebApplicationBuilder webApplicationBuilder =
        WebApplication.CreateBuilder(webApplicationOptions);

      IList<IConfigurationSource> configurationSources = webApplicationBuilder.Configuration.Sources;
      for (int index = configurationSources.Count - 1; index >= 0; index--)
      {
        if (configurationSources[index] is JsonConfigurationSource jsonConfigurationSource && jsonConfigurationSource.Path == "secrets.json")
        {
          configurationSources.RemoveAt(index);
        }
      }

      string consumerOverridePath = Path.Combine(
        AppContext.BaseDirectory, $"appsettings.{webApplicationBuilder.Environment.ApplicationName}.test.json");
      if (File.Exists(consumerOverridePath))
      {
        JsonConfigurationSource jsonConfigurationSource = new() { Path = consumerOverridePath };
        jsonConfigurationSource.ResolveFileProvider();
        string environmentSettings = $"appsettings.{webApplicationBuilder.Environment.EnvironmentName}.json";
        JsonConfigurationSource environmentJsonConfigurationSource = configurationSources.OfType<JsonConfigurationSource>()
          .Last(jsonConfigurationSource => jsonConfigurationSource.Path == environmentSettings);
        configurationSources.Insert(configurationSources.IndexOf(environmentJsonConfigurationSource) + 1, jsonConfigurationSource);
      }

      if (configurationOverrides is not null)
      {
        webApplicationBuilder.Configuration.AddInMemoryCollection(configurationOverrides);
      }

      webApplicationBuilder.WebHost
        .UseUrls(urls)
        .UseShutdownTimeout(TimeSpan.FromSeconds(30));

      Configuration = webApplicationBuilder.Configuration;
      TProgram.ConfigureServices(webApplicationBuilder.Services, webApplicationBuilder.Configuration);
      configureServicesDelegate?.Invoke(webApplicationBuilder.Services);

      WebApplication = webApplicationBuilder.Build();
      TProgram.ConfigureMiddleware(WebApplication);
      TProgram.ConfigureEndpoints(WebApplication);

      ServiceProvider = WebApplication.Services;

      try
      {
        IHostApplicationLifetime hostApplicationLifetime = ServiceProvider.GetRequiredService<IHostApplicationLifetime>();
        TaskCompletionSource serverStartedTcsTaskCompletionSource = new();
        hostApplicationLifetime.ApplicationStarted.Register(() => serverStartedTcsTaskCompletionSource.TrySetResult());

        Task runTask = WebApplication.RunAsync();

        Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(30));
        Task completed = Task.WhenAny(serverStartedTcsTaskCompletionSource.Task, runTask, timeoutTask).GetAwaiter().GetResult();

        if (completed == runTask)
          runTask.GetAwaiter().GetResult();

        if (completed == timeoutTask)
        {
          throw new TimeoutException(
            $"WebApplication for {typeof(TProgram).FullName} did not signal ApplicationStarted within 30s. " +
            $"Urls: {string.Join(", ", urls)}");
        }

        if (runTask.IsFaulted)
          runTask.GetAwaiter().GetResult();

        Console.WriteLine("======= WebApplication Started ======");
        Started = true;
      }
      catch (Exception)
      {
        Console.WriteLine("======= Failed to Start WebApplication Disposing ======");
        WebApplication.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Console.WriteLine("======= WebApplication.Disposed ======");
        throw;
      }
    }
    catch (Exception)
    {
      ValidatorOptionsGuard.Exit();
      throw;
    }
  }

  protected virtual async ValueTask DisposeAsyncCore()
  {
    Console.WriteLine("==== Application.DisposeAsyncCore ====");
    if (Disposed) return;

    Disposed = true;
    try
    {
      if (Started)
      {
        Console.WriteLine("==== Wait till WebApplication Stops ====");
        await WebApplication.StopAsync();
        Started = false;
      }

      Console.WriteLine("==== Now dispose of WebApplication ====");
      await WebApplication.DisposeAsync();
    }
    finally
    {
      ValidatorOptionsGuard.Exit();
    }
  }

  public async ValueTask DisposeAsync()
  {
    Console.WriteLine("==== Application.DisposeAsync ====");
    await DisposeAsyncCore();
    GC.SuppressFinalize(this);
  }
}
