#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Well-known provider URLs map back to a preset; anything else, including localhost, is Other.
#endregion

#region Design
// No NoWarn preamble. The test class is internal, so CA1707 does not see the Jaribu underscores.
// The other canonical preamble ids do not fire on this file.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class ChatTargetProviders_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ChatTargetProviders_Given_>();

    [Input("https://api.x.ai/v1", "xai")]
    [Input("https://api.x.ai/v1/", "xai")]
    [Input("https://api.openai.com/v1", "openai")]
    [Input("https://openrouter.ai/api/v1", "openrouter")]
    [Input("https://generativelanguage.googleapis.com/v1beta/openai", "gemini")]
    [Input("https://api.anthropic.com/v1", "anthropic")]
    [Input("https://api.groq.com/openai/v1", "groq")]
    [Input("https://api.mistral.ai/v1", "mistral")]
    [Input("https://api.deepseek.com/v1", "deepseek")]
    [Input("https://llm.example.test/openai/v1", "other")]
    [Input("http://localhost:11434/v1", "other")]
    [Input("", "other")]
    public static Task MatchId_Should_Map_Normalized_Urls(string endpoint, string id)
    {
      ChatTargetProviders.MatchId(endpoint).ShouldBe(id);
      ChatTargetProviders.All.ShouldNotContain(preset =>
        preset.Endpoint != null && preset.Endpoint.Contains("localhost", StringComparison.OrdinalIgnoreCase));
      return Task.CompletedTask;
    }
  }
}
