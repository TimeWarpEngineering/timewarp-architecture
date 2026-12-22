#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the agent-identity CLI: keygen, key-id, register, token, whoami, demo, money-path.
#endregion
#region Design
// TimeWarp.Nuru multi-file runfile mirroring tools/dev-cli/. ProjectReference to
// TimeWarp.Identity: the register and token ceremonies are AgentIdentityClient and AgentKeyPair
// from that library (task 591), the same client .NET agents reference, so this tool holds no
// second copy of the challenge, signing, or wire code. CLI-local wire DTOs only
// (no web-contracts dependency): this tool must remain a thin HTTP client that any
// agent author can copy without the template's contract assembly.
// money-path walks register → metered 402 → optional live PAYMENT-SIGNATURE;
// mock facilitator continuous proof stays in Jaribu host tests (CI).
// UseMicrosoftDependencyInjection keeps service types internal: Nuru source-generated
// DI requires public types, and internal services stay out of test discovery.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("agent")
  .WithDescription("Agent identity CLI — keygen, key-id, register, token, whoami, demo, money-path")
  .UseMicrosoftDependencyInjection()
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddSingleton<PathDefaults>();
    serviceCollection.AddSingleton<CliJson>();
    serviceCollection.AddSingleton<LocalKeyStore>();
    serviceCollection.AddSingleton<IOsAgentKeyStore>(_ => OsAgentKeyStores.Create());
    serviceCollection.AddSingleton<AgentKeyCustody>();
    serviceCollection.AddSingleton<AgentHttpClient>();
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args).ConfigureAwait(false);
