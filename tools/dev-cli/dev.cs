#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the dev CLI
#endregion
#region Design
// Sync forwards the engine's version-specific arguments before Nuru parses them, so it stays
// outside endpoint discovery and capabilities. The fresh-clone shell launcher does the same.
// Run the bundled tool outside the checkout to isolate it from broken app restore settings.
// Thin wrapper around TimeWarp.Nuru to execute development commands.
// Shared endpoints (clean, self-install, check-version) come from TimeWarp.Nuru.DevCli.
// The template repository's packable set adds the template pack to the DevCli source/ scan
// (services/architecture-packable-project-service.cs, task 533); a generated app keeps the scan.
// UseTelemetry is on so a CI job or a ganda walk that shells out to dev exports one
// command span. ServiceName is the literal timewarp-architecture-dev. An unset
// OTEL_EXPORTER_OTLP_ENDPOINT exports nothing.
#endregion

if (args is ["sync", ..])
{
  string root = Directory.GetCurrentDirectory();
  if (!Directory.Exists(Path.Combine(root, ".sync")))
  {
    Terminal.WriteErrorLine("Run dev sync at a generated application's Git root with its .sync directory. See sync.md.");
    return 1;
  }

  return await DotNet.Builder()
    .WithArguments(["tool", "exec", "--source", Path.Combine(root, ".sync"), "TimeWarp.Sync@1.0.2", "--", root, .. args.Skip(1)])
    .WithWorkingDirectory(Path.GetTempPath())
    .WithNoValidation()
    .RunAsync();
}

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-architecture")
  .UseTelemetry(nuruTelemetryOptions => nuruTelemetryOptions.ServiceName = "timewarp-architecture-dev")
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddSingleton<IRepoCleanService, RepoCleanService>();
    serviceCollection.AddSingleton<NuGetVersionService>();
    serviceCollection.AddSingleton<IRepoConfigService, RepoConfigService>();
#if templateRepository
    serviceCollection.AddSingleton<IPackableProjectService, ArchitecturePackableProjectService>();
#else
    serviceCollection.AddSingleton<IPackableProjectService, PackableProjectService>();
#endif
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args);