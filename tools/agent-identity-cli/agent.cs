#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the agent-identity demo CLI, including the money-path command.
#endregion
#region Design
// TimeWarp.Nuru multi-file runfile mirroring tools/dev-cli/. ProjectReference to
// TimeWarp.Identity so signing uses AgentKeyProof.BuildSignedData (library pin) —
// never a private mirror of the signed-data construction. CLI-local wire DTOs only
// (no web-contracts dependency): this tool must remain a thin HTTP client that any
// agent author can copy without the template's contract assembly.
// money-path walks register → metered 402 → optional live PAYMENT-SIGNATURE;
// mock facilitator continuous proof stays in Jaribu host tests (CI).
// UseMicrosoftDependencyInjection keeps service types internal: Nuru source-generated
// DI requires public types, and internal services stay out of test discovery.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("agent")
  .WithDescription("Agent identity demo CLI — keygen, register, token, whoami, money-path")
  .UseMicrosoftDependencyInjection()
  .ConfigureServices(services =>
  {
    services.AddSingleton<PathDefaults>();
    services.AddSingleton<CliJson>();
    services.AddSingleton<LocalKeyStore>();
    services.AddSingleton<AgentHttpClient>();
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args).ConfigureAwait(false);
