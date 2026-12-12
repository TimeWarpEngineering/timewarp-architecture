#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host chat target is an atomic (Endpoint, Model, ApiKey) triplet with no xAI fallback.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using Shouldly;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class HostChatTarget_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<HostChatTarget_Given_>();

    public static Task Blank_ApiKey_Is_Not_A_Host_Target()
    {
      HostChatTarget.From(new AiChatOptions()).ShouldBeNull();
      HostChatTarget.From(new AiChatOptions { ApiKey = "  " }).ShouldBeNull();
      HostChatTarget.IncompleteReason(new AiChatOptions()).ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task Complete_Xai_Triplet_Activates_The_Host_Target()
    {
      ChatTarget? chatTarget = HostChatTarget.From(new AiChatOptions
      {
        ApiKey = "xai-host-key-398-hhhh",
        Endpoint = AiChatDefaults.DefaultEndpoint,
        Model = AiChatDefaults.DefaultModel
      });

      chatTarget.ShouldNotBeNull();
      chatTarget.Endpoint.ShouldBe(AiChatDefaults.DefaultEndpoint);
      chatTarget.Model.ShouldBe(AiChatDefaults.DefaultModel);
      chatTarget.ApiKey.ShouldBe("xai-host-key-398-hhhh");
      chatTarget.ToString().ShouldNotContain("xai-host-key");
      return Task.CompletedTask;
    }

    public static Task Non_Xai_Https_Host_Is_Accepted()
    {
      ChatTarget? chatTarget = HostChatTarget.From(new AiChatOptions
      {
        ApiKey = "openrouter-key-398",
        Endpoint = "https://openrouter.ai/api/v1/",
        Model = "openai/gpt-4o"
      });

      chatTarget.ShouldNotBeNull();
      chatTarget.Endpoint.ShouldBe("https://openrouter.ai/api/v1");
      chatTarget.Model.ShouldBe("openai/gpt-4o");
      return Task.CompletedTask;
    }

    public static Task Local_Http_Ollama_Host_Is_Accepted()
    {
      ChatTarget? chatTarget = HostChatTarget.From(new AiChatOptions
      {
        ApiKey = "ollama-local-key",
        Endpoint = "http://localhost:11434/v1",
        Model = "llama3.1"
      });

      chatTarget.ShouldNotBeNull();
      chatTarget.Endpoint.ShouldBe("http://localhost:11434/v1");
      chatTarget.Model.ShouldBe("llama3.1");
      return Task.CompletedTask;
    }

    public static Task Missing_Endpoint_Names_AI_Endpoint()
    {
      AiChatOptions aiChatOptions = new()
      {
        ApiKey = "xai-host-key-398-hhhh",
        Model = AiChatDefaults.DefaultModel
      };

      string? reason = HostChatTarget.IncompleteReason(aiChatOptions);
      reason.ShouldNotBeNull();
      reason.ShouldContain(AiChatDefaults.EndpointKey);
      reason.ShouldContain(AiChatDefaults.ApiKeyKey);
      reason.ShouldNotContain("xai-host-key");
      Should.Throw<InvalidOperationException>(() => HostChatTarget.From(aiChatOptions))
        .Message.ShouldBe(reason);
      return Task.CompletedTask;
    }

    public static Task Missing_Model_Names_AI_Model()
    {
      AiChatOptions aiChatOptions = new()
      {
        ApiKey = "xai-host-key-398-hhhh",
        Endpoint = AiChatDefaults.DefaultEndpoint
      };

      string? reason = HostChatTarget.IncompleteReason(aiChatOptions);
      reason.ShouldNotBeNull();
      reason.ShouldContain(AiChatDefaults.ModelKey);
      reason.ShouldNotContain(AiChatDefaults.EndpointKey + " and");
      Should.Throw<InvalidOperationException>(() => HostChatTarget.From(aiChatOptions));
      return Task.CompletedTask;
    }

    public static Task Invalid_Host_Endpoint_Is_Rejected()
    {
      ChatTargetFields.IsAcceptableHostEndpoint("https://user:pass@llm.example.test/v1").ShouldBeFalse();
      ChatTargetFields.IsAcceptableHostEndpoint("https://llm.example.test/v1?x=1").ShouldBeFalse();
      ChatTargetFields.IsAcceptableHostEndpoint("ftp://localhost:11434/v1").ShouldBeFalse();
      ChatTargetFields.IsAcceptableHostEndpoint("http://localhost:11434/v1").ShouldBeTrue();
      ChatTargetFields.IsAcceptableEndpoint("http://localhost:11434/v1").ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Validator_Allows_A_Missing_Key_And_Rejects_A_Partial_Triplet()
    {
      new AiChatOptionsValidator().Validate(new AiChatOptions()).IsValid.ShouldBeTrue();
      new AiChatOptionsValidator().Validate(new AiChatOptions
      {
        ApiKey = "xai-host-key-398-hhhh",
        Endpoint = AiChatDefaults.DefaultEndpoint,
        Model = AiChatDefaults.DefaultModel
      }).IsValid.ShouldBeTrue();
      FluentValidation.Results.ValidationResult missingEndpointValidationResult =
        new AiChatOptionsValidator().Validate(new AiChatOptions
        {
          ApiKey = "xai-host-key-398-hhhh",
          Model = AiChatDefaults.DefaultModel
        });
      missingEndpointValidationResult.IsValid.ShouldBeFalse();
      missingEndpointValidationResult.Errors[0].ErrorMessage.ShouldContain(AiChatDefaults.EndpointKey);
      missingEndpointValidationResult.Errors[0].ErrorMessage.ShouldNotContain("xai-host-key");
      return Task.CompletedTask;
    }
  }
}
