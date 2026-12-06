#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: offered methods are the listed ones, Microsoft365 also needs settings; emptied store re-seeds; JSON has no tenant list.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity
{

  using System.Text.Json;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Identity.GetSignInMethods;
  using MethodsHandler = TimeWarp.Architecture.Features.Identity.Application.GetSignInMethods.Handler;

  [TestTag("Contracts")]
  internal class GetSignInMethodsResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetSignInMethodsResponse_Given_>();

    public static Task Json_Should_Expose_The_Method_List_And_Passkey_Audience()
    {
      Response response = new([SignInMethod.Passkey, SignInMethod.Microsoft365], passkeyAudience: PasskeyAudience.AdministratorsOnly);
      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldBe("""{"methods":["Passkey","Microsoft365"],"passkeyAudience":"AdministratorsOnly"}""");
      json.ShouldNotContain("tenant");
      json.ShouldNotContain("bootstrap");
      json.ShouldNotContain("prompt");
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      parsedResponse.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class GetSignInMethodsHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetSignInMethodsHandler_Given_>();

    public static async Task Settings_Disabled_Should_Omit_Microsoft365()
    {
      MethodsHandler handler = await HandlerAsync(microsoft365Listed: true, settingsEnabled: false);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.AsT0.Methods.ShouldBe([SignInMethod.Passkey]);
    }

    public static async Task Microsoft365_Not_Listed_Should_Omit_It()
    {
      MethodsHandler handler = await HandlerAsync(microsoft365Listed: false, settingsEnabled: true);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.AsT0.Methods.ShouldBe([SignInMethod.Passkey]);
    }

    public static async Task Both_Listed_And_Enabled_Should_Offer_Both()
    {
      MethodsHandler handler = await HandlerAsync(microsoft365Listed: true, settingsEnabled: true);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.AsT0.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
    }

    public static async Task Deleted_Row_Should_Offer_From_Seeded_Policy()
    {
      InMemorySiteSettingsStore originalInMemorySiteSettingsStore = new();
      await originalInMemorySiteSettingsStore.AddAsync(SiteSettings.Create(false, false, PasskeyPromptMode.Soft));
      InMemorySiteSettingsStore emptiedInMemorySiteSettingsStore = new();
      IOptions<SignInOptions> signInOptions = Options.Create(new SignInOptions
      {
        Methods = [SignInMethod.Passkey, SignInMethod.Microsoft365]
      });
      IOptions<EntraAuthenticationOptions> entraOptions = Options.Create(
        new EntraAuthenticationOptions { AllowBootstrap = false });
      MethodsHandler beforeHandler = new(signInOptions, originalInMemorySiteSettingsStore);
      MethodsHandler afterHandler = new(
        signInOptions,
        new SeedOnReadSiteSettingsStore(
          emptiedInMemorySiteSettingsStore,
          new SiteSettingsSeeder(emptiedInMemorySiteSettingsStore, entraOptions, signInOptions, NullLogger<SiteSettingsSeeder>.Instance),
          isDevelopment: false,
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));

      Response beforeResponse = (await beforeHandler.Handle(new Query(), default)).AsT0;
      beforeResponse.Methods.ShouldBe([SignInMethod.Passkey]);
      beforeResponse.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
      Response afterResponse = (await afterHandler.Handle(new Query(), default)).AsT0;
      afterResponse.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
      afterResponse.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
      SiteSettings? seededSiteSettings = await emptiedInMemorySiteSettingsStore.GetAsync();
      seededSiteSettings.ShouldNotBeNull();
      seededSiteSettings.EntraSignInEnabled.ShouldBeTrue();
    }

    public static async Task Stored_Audience_Should_Be_Reported()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));
      MethodsHandler handler = new(
        Options.Create(new SignInOptions { Methods = [SignInMethod.Passkey] }),
        inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.AsT0.Methods.ShouldBe([SignInMethod.Passkey]);
      result.AsT0.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
    }

    private static async Task<MethodsHandler> HandlerAsync(bool microsoft365Listed, bool settingsEnabled)
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(settingsEnabled, false, PasskeyPromptMode.Soft));
      IOptions<SignInOptions> signInOptions = Options.Create(new SignInOptions
      {
        Methods = microsoft365Listed
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey]
      });
      return new MethodsHandler(signInOptions, inMemorySiteSettingsStore);
    }
  }
}
