#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007

#region Purpose
// The admin chat target status round-trips, and neither the status nor a clear command carries the key.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using System.Text.Json;
  using Shouldly;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class ChatTargetStatus_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ChatTargetStatus_Given_>();

    public static Task Status_Should_RoundTrip_Without_An_ApiKey_Property()
    {
      GetChatTarget.Response response = new(
        managedByHost: false,
        configured: true,
        storageAvailable: true,
        canChange: true,
        needsReplacement: false,
        suffix: "aaaa",
        endpoint: "https://llm.example.test/v1",
        model: "example-chat-1",
        setAt: new DateTimeOffset(2026, 10, 22, 4, 22, 0, TimeSpan.Zero),
        setByPrincipalId: PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")),
        setupHint: AiChatDefaults.DeployedSetupHint);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldNotContain("xai-");
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      string[] names = [.. jsonDocument.RootElement.EnumerateObject().Select(static jsonProperty => jsonProperty.Name).Order(StringComparer.Ordinal)];
      names.ShouldNotContain("apiKey");
      names.ShouldBe(
      [
        "canChange",
        "configured",
        "endpoint",
        "managedByHost",
        "model",
        "needsReplacement",
        "setAt",
        "setByPrincipalId",
        "setupHint",
        "storageAvailable",
        "suffix"
      ]);

      GetChatTarget.Response? parsedResponse =
        JsonSerializer.Deserialize<GetChatTarget.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.Suffix.ShouldBe("aaaa");
      parsedResponse.Endpoint.ShouldBe("https://llm.example.test/v1");
      parsedResponse.Model.ShouldBe("example-chat-1");
      parsedResponse.Configured.ShouldBeTrue();
      parsedResponse.SetByPrincipalId.ShouldBe(response.SetByPrincipalId);
      parsedResponse.SetupHint.ShouldBe(response.SetupHint);
      return Task.CompletedTask;
    }

    public static Task User_Status_Should_RoundTrip_Without_An_ApiKey_Property()
    {
      GetUserChatTarget.Response response = new(
        visible: true,
        aiByokMode: AiByokMode.Allow,
        configured: true,
        needsReplacement: false,
        canChange: true,
        storageAvailable: true,
        supersededByHost: false,
        suffix: "aaaa",
        endpoint: "https://user-llm.example.test/v1",
        model: "example-user-model");

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldNotContain("xai-");
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      string[] names = [.. jsonDocument.RootElement.EnumerateObject().Select(static jsonProperty => jsonProperty.Name).Order(StringComparer.Ordinal)];
      names.ShouldNotContain("apiKey");
      names.ShouldBe(
      [
        "aiByokMode",
        "canChange",
        "configured",
        "endpoint",
        "hostEndpoint",
        "hostModel",
        "model",
        "needsReplacement",
        "storageAvailable",
        "suffix",
        "supersededByHost",
        "visible"
      ]);

      GetUserChatTarget.Response? parsedResponse =
        JsonSerializer.Deserialize<GetUserChatTarget.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.Visible.ShouldBeTrue();
      parsedResponse.AiByokMode.ShouldBe(AiByokMode.Allow);
      parsedResponse.Suffix.ShouldBe("aaaa");
      parsedResponse.SupersededByHost.ShouldBeFalse();
      parsedResponse.Endpoint.ShouldBe("https://user-llm.example.test/v1");
      parsedResponse.Model.ShouldBe("example-user-model");
      parsedResponse.HostEndpoint.ShouldBeNull();
      parsedResponse.HostModel.ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task User_Status_Should_RoundTrip_Host_Endpoint_And_Model()
    {
      GetUserChatTarget.Response response = new(
        visible: true,
        aiByokMode: AiByokMode.Allow,
        configured: true,
        needsReplacement: false,
        canChange: true,
        storageAvailable: true,
        supersededByHost: true,
        suffix: "aaaa",
        endpoint: "https://user-llm.example.test/v1",
        model: "example-user-model",
        hostEndpoint: "http://localhost:11434/v1",
        hostModel: "llama3.1");

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldNotContain("xai-");
      json.ShouldContain("http://localhost:11434/v1");
      json.ShouldContain("llama3.1");
      GetUserChatTarget.Response? parsedResponse =
        JsonSerializer.Deserialize<GetUserChatTarget.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.SupersededByHost.ShouldBeTrue();
      parsedResponse.HostEndpoint.ShouldBe("http://localhost:11434/v1");
      parsedResponse.HostModel.ShouldBe("llama3.1");
      parsedResponse.Endpoint.ShouldBe("https://user-llm.example.test/v1");
      return Task.CompletedTask;
    }

    public static Task Set_Command_Should_Carry_The_Key_And_The_Response_Should_Not()
    {
      const string secret = "xai-test-key-398-aaaa";
      SetChatTarget.Command command = new() { Endpoint = "https://llm.example.test/v1", Model = "example-chat-1", ApiKey = secret };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("apiKey");
      commandJson.ShouldContain("\"endpoint\"");
      commandJson.ShouldContain("\"model\"");
      SetChatTarget.Command? parsedCommand =
        JsonSerializer.Deserialize<SetChatTarget.Command>(commandJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.ApiKey.ShouldBe(secret);
      parsedCommand.Endpoint.ShouldBe("https://llm.example.test/v1");
      parsedCommand.Model.ShouldBe("example-chat-1");

      string responseJson = JsonSerializer.Serialize(
        new SetChatTarget.Response(
          managedByHost: false,
          configured: true,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: "aaaa",
          endpoint: null,
          model: null,
          setAt: null,
          setByPrincipalId: null,
          setupHint: AiChatDefaults.DeployedSetupHint),
        ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldNotContain(secret);
      using JsonDocument responseJsonDocument = JsonDocument.Parse(responseJson);
      responseJsonDocument.RootElement.EnumerateObject().Select(static jsonProperty => jsonProperty.Name)
        .ShouldNotContain("apiKey");
      return Task.CompletedTask;
    }

    [Input("https://api.x.ai/v1", "grok-4.7", "xai-test-key-398-aaaa", true)]
    [Input("https://llm.example.test/openai/v1", "llama3.1", "local-key-12345", true)]
    [Input("http://localhost:11434/v1/", "llama3.1", "local-key-12345", false)]
    [Input("http://llm.example.test/v1", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("ftp://llm.example.test/v1", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("/v1", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("https://user:pass@llm.example.test/v1", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("https://llm.example.test/v1?api-version=1", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("https://llm.example.test/v1#frag", "grok-4.7", "xai-test-key-398-aaaa", false)]
    [Input("https://api.x.ai/v1", "", "xai-test-key-398-aaaa", false)]
    [Input("https://api.x.ai/v1", "grok 4", "xai-test-key-398-aaaa", false)]
    [Input("https://api.x.ai/v1", "grok-4.7", "short", false)]
    [Input("https://api.x.ai/v1", "grok-4.7", "has a space in it", false)]
    public static Task Set_Validator_Should_Check_All_Three_Fields(string endpoint, string model, string apiKey, bool valid)
    {
      SetChatTarget.Command command = new() { Endpoint = endpoint, Model = model, ApiKey = apiKey };
      FluentValidation.Results.ValidationResult validationResult = new SetChatTarget.Validator().Validate(command);
      SetUserChatTarget.Command userCommand = new() { Endpoint = endpoint, Model = model, ApiKey = apiKey };
      FluentValidation.Results.ValidationResult userValidationResult = new SetUserChatTarget.Validator().Validate(userCommand);

      validationResult.IsValid.ShouldBe(valid);
      userValidationResult.IsValid.ShouldBe(valid);
      foreach (FluentValidation.Results.ValidationFailure validationFailure in validationResult.Errors)
      {
        validationFailure.ErrorMessage.ShouldNotContain(apiKey);
      }

      return Task.CompletedTask;
    }

    public static Task Endpoint_Should_Be_Stored_Without_A_Trailing_Slash()
    {
      ChatTargetFields.NormalizeEndpoint(" https://llm.example.test/v1/ ").ShouldBe("https://llm.example.test/v1");
      ChatTargetFields.SameEndpoint("https://api.x.ai/v1/", "https://api.x.ai/v1").ShouldBeTrue();
      ChatTargetFields.SameEndpoint("https://api.x.ai/v1", "https://api.openai.com/v1").ShouldBeFalse();
      return Task.CompletedTask;
    }
  }
}
