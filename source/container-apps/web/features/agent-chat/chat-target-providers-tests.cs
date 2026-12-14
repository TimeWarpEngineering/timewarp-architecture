#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Well-known provider URLs map back to a preset; anything else, including localhost, is Other. Each preset carries the request shape the probe and chat completions use.
#endregion

#region Design
// No NoWarn preamble. The test class is internal, so CA1707 does not see the Jaribu underscores.
// The other canonical preamble ids do not fire on this file.
// Every_Preset_Has_An_Explicit_Request_Shape lists the expected shape per preset id. A preset
// added to ChatTargetProviders.All without a row here fails, and the Preset constructor already
// refuses to compile without a shape.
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

    public static Task Every_Preset_Has_An_Explicit_Request_Shape()
    {
      Dictionary<string, (string Headers, string ValidatePath, string? ListQuery, string? PageAfter, string? Prefix)> expected =
        new(StringComparer.Ordinal)
        {
          ["xai"] = ("", "/models", null, null, null),
          ["openai"] = ("", "/models", null, null, null),
          ["openrouter"] = ("", "/key", null, null, null),
          ["gemini"] = ("", "/models", null, null, "models/"),
          ["anthropic"] = ("anthropic-version=2023-06-01", "/models", "limit=1000", "after_id", null),
          ["groq"] = ("", "/models", null, null, null),
          ["mistral"] = ("", "/models", null, null, null),
          ["deepseek"] = ("", "/models", null, null, null)
        };

      List<ChatTargetProviders.Preset> presets = [.. ChatTargetProviders.All.Where(static preset => !preset.IsOther)];
      presets.Select(static preset => preset.Id).Order(StringComparer.Ordinal)
        .ShouldBe(expected.Keys.Order(StringComparer.Ordinal));
      foreach (ChatTargetProviders.Preset preset in presets)
      {
        ChatTargetRequestShape chatTargetRequestShape = preset.ChatTargetRequestShape;
        chatTargetRequestShape.ShouldNotBeNull();
        (string headers, string validatePath, string? listQuery, string? pageAfter, string? prefix) = expected[preset.Id];
        string.Join(";", chatTargetRequestShape.Headers.Select(static headerKeyValuePair => headerKeyValuePair.Key + "=" + headerKeyValuePair.Value))
          .ShouldBe(headers, preset.Id);
        chatTargetRequestShape.ValidatePath.ShouldBe(validatePath, preset.Id);
        chatTargetRequestShape.ListQuery.ShouldBe(listQuery, preset.Id);
        chatTargetRequestShape.PageAfterParameter.ShouldBe(pageAfter, preset.Id);
        chatTargetRequestShape.ModelIdPrefix.ShouldBe(prefix, preset.Id);
        ChatTargetProviders.ShapeFor(preset.Endpoint).ShouldBeSameAs(chatTargetRequestShape, preset.Id);
      }

      return Task.CompletedTask;
    }

    [Input("https://llm.example.test/openai/v1")]
    [Input("http://localhost:11434/v1")]
    [Input("")]
    public static Task ShapeFor_Other_Is_Plain_OpenAi_Compatible(string endpoint)
    {
      ChatTargetRequestShape chatTargetRequestShape = ChatTargetProviders.ShapeFor(endpoint);
      chatTargetRequestShape.ShouldBeSameAs(ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape);
      chatTargetRequestShape.Headers.ShouldBeEmpty();
      chatTargetRequestShape.ValidatePath.ShouldBe("/models");
      chatTargetRequestShape.ListQuery.ShouldBeNull();
      chatTargetRequestShape.PageAfterParameter.ShouldBeNull();
      chatTargetRequestShape.ModelIdPrefix.ShouldBeNull();
      ChatTargetProviders.Find(ChatTargetProviders.OtherId)!.ChatTargetRequestShape
        .ShouldBeSameAs(ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape);
      return Task.CompletedTask;
    }
  }
}
