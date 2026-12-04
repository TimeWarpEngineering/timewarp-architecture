#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: GetAssistantIdentity round-trip, mock avatar agrees with the generator, default and
// renamed names, deterministic avatar that changes on rename, unmigrated store falls back to Akili.
#endregion

#region Design
// MockAvatar_Should_Match_The_Generator: web-contracts does not reference TimeWarp.Multiavatar, so
// the mock is a precomputed copy.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{

  using System.Text.Json;
  using System.Threading.Tasks;
  using OneOf;
  using Shouldly;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.GetAssistantIdentity;
  using AssistantIdentity = TimeWarp.Architecture.Features.Settings.Application.GetAssistantIdentity;

  [TestTag("Contracts")]
  internal class GetAssistantIdentityResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetAssistantIdentityResponse_Given_>();

    public static Task ValidResponse_Should_RoundTripThroughJson()
    {
      Response response = new("Zawadi", "data:image/svg+xml;base64,PHN2Zy8+");

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.Name.ShouldBe("Zawadi");
      parsedResponse.Avatar.ShouldBe("data:image/svg+xml;base64,PHN2Zy8+");
      json.ShouldNotContain("passkeyPromptMode");
      json.ShouldNotContain("entraSignInEnabled");
      return Task.CompletedTask;
    }

    public static Task MockFactory_Should_Return_Akili()
    {
      Response response = GetMockResponseFactory()(new Query());
      response.Name.ShouldBe("Akili");
      response.Avatar.ShouldBe(MockAvatar);
      return Task.CompletedTask;
    }

    public static Task MockAvatar_Should_Match_The_Generator()
    {
      MockAvatar.ShouldBe(AssistantIdentity.AvatarFor(AssistantNameRules.Default));
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class GetAssistantIdentityHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetAssistantIdentityHandler_Given_>();

    public static async Task Default_Settings_Should_Return_Akili_With_Its_Avatar()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());

      Response response = await IdentityFrom(inMemorySiteSettingsStore);

      response.Name.ShouldBe("Akili");
      response.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
      response.Avatar.ShouldBe(AssistantIdentity.AvatarFor("Akili"));
    }

    public static async Task Rename_Should_Change_The_Name_And_The_Avatar()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      Response beforeResponse = await IdentityFrom(inMemorySiteSettingsStore);

      SiteSettings currentSiteSettings = (await inMemorySiteSettingsStore.GetAsync())!;
      currentSiteSettings.RenameAssistant("Zawadi");
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
      Response afterResponse = await IdentityFrom(inMemorySiteSettingsStore);

      afterResponse.Name.ShouldBe("Zawadi");
      afterResponse.Avatar.ShouldNotBe(beforeResponse.Avatar);
      afterResponse.Avatar.ShouldBe(AssistantIdentity.AvatarFor("Zawadi"));
    }

    public static Task Avatar_Should_Be_Deterministic_Per_Name()
    {
      AssistantIdentity.AvatarFor("Zawadi").ShouldBe(AssistantIdentity.AvatarFor("Zawadi"));
      AssistantIdentity.AvatarFor("Zawadi").ShouldNotBe(AssistantIdentity.AvatarFor("Akili"));
      return Task.CompletedTask;
    }

    public static async Task Empty_Store_Should_Fall_Back_To_The_Default_Name()
    {
      Response response = await IdentityFrom(new InMemorySiteSettingsStore());

      response.Name.ShouldBe(AssistantNameRules.Default);
      response.Avatar.ShouldBe(MockAvatar);
    }

    private static async Task<Response> IdentityFrom(ISiteSettingsStore siteSettingsStore)
    {
      OneOf<Response, SharedProblemDetails> result =
        await new AssistantIdentity.Handler(siteSettingsStore).Handle(new Query(), default);
      result.IsT0.ShouldBeTrue();
      return result.AsT0;
    }
  }
}
