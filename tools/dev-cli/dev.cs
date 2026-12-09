#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the dev CLI
#endregion
#region Design
// Thin wrapper around TimeWarp.Nuru to execute development commands.
// Shared endpoints (clean, self-install, check-version) come from TimeWarp.Nuru.DevCli.
// The template repository's packable set adds the template pack to the DevCli source/ scan
// (services/architecture-packable-project-service.cs, task 533); a generated app keeps the scan.
// UseTelemetry is on so a CI job or a ganda walk that shells out to dev exports one
// command span. ServiceName is the literal timewarp-architecture-dev. An unset
// OTEL_EXPORTER_OTLP_ENDPOINT exports nothing.
// The template repository fills the GitHub Packages restore credential from `gh auth token` before
// build, test, and workflow (services/github-packages-restore.cs, task 589); a generated app has no
// GitHub Packages source.
#endregion

#if templateRepository
if (GitHubPackagesRestore.CommandRestores(args))
{
  await GitHubPackagesRestore.PrepareAsync();
}
#endif

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-architecture")
  .UseTelemetry(options => options.ServiceName = "timewarp-architecture-dev")
  .ConfigureServices(services =>
  {
    services.AddSingleton<IRepoCleanService, RepoCleanService>();
    services.AddSingleton<NuGetVersionService>();
    services.AddSingleton<IRepoConfigService, RepoConfigService>();
#if templateRepository
    services.AddSingleton<IPackableProjectService, ArchitecturePackableProjectService>();
#else
    services.AddSingleton<IPackableProjectService, PackableProjectService>();
#endif
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args);