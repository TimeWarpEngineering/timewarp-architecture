#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:include assistant-chat-target-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property UseArchitectureAttributesNamespace=true

#region Purpose
// Jaribu runfile: the passkey-host-not-allowed setup row (task 629) appears while the site has
// refused a passkey ceremony on a host, names that host, cannot be marked intended, and clears
// when that host is allowed.
#endregion

#region Design
// The facts drive the real GetSiteSettings and MarkAuthenticationSetupIntended handlers over an
// in-memory store with one PasskeyHostSightings, the singleton the passkey selector writes in
// web-server. The site row starts with PasskeyAudience Anyone, so new-passkey-accounts-open shows
// beside the host row; Microsoft 365 is not wired, so no Microsoft 365 row shows.
// The sightings cap is request input from forged hosts, so the last fact pins that it stays at
// Capacity distinct hosts and folds case.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Architecture.Features.Settings.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class PasskeyHostSetupRowGiven
  {
    private const string PasskeyOpen = "new-passkey-accounts-open";
    private const string PasskeyHostNotAllowed = AuthenticationSetupChecklist.PasskeyHostNotAllowedId;
    private const string PublicHost = "arch.example.test";

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<PasskeyHostSetupRowGiven>();

    public static async Task ARefusedHostShowsARowNamingItUntilThatHostIsAllowed()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      PasskeyHostSightings passkeyHostSightings = new();
      (await Read(inMemorySiteSettingsStore, passkeyHostSightings)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);

      passkeyHostSightings.Refused("Arch.Example.Test");
      List<AuthenticationSetupChecklistItem> rows = await Read(inMemorySiteSettingsStore, passkeyHostSightings);
      rows.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyHostNotAllowed, PasskeyOpen]);
      AuthenticationSetupChecklistItem hostAuthenticationSetupChecklistItem = rows[0];
      hostAuthenticationSetupChecklistItem.Text.ShouldBe(
        $"This site was reached at {PublicHost}, which is not set up for passkeys, so nobody can sign in with a passkey there.");
      hostAuthenticationSetupChecklistItem.Dismissable.ShouldBeFalse();
      hostAuthenticationSetupChecklistItem.PagePath.ShouldBe("/Admin/Authentication");
      hostAuthenticationSetupChecklistItem.Anchor.ShouldBe("setup-passkey-audience");

      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> refused =
        await new TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler(
            inMemorySiteSettingsStore,
            Unwired(),
            passkeyHostSightings,
            FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget)
          .Handle(new MarkAuthenticationSetupIntended.Command { ItemId = PasskeyHostNotAllowed }, default);
      refused.IsT1.ShouldBeTrue();
      refused.AsT1.Status.ShouldBe(400);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      passkeyHostSightings.Allowed(PublicHost);
      (await Read(inMemorySiteSettingsStore, passkeyHostSightings)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
    }

    public static Task SeveralRefusedHostsAreNamedInOneRow()
    {
      var siteSettings = SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts);
      var authenticationWiring = new AuthenticationWiring(Microsoft365Wired: false, HomeTenantId: null)
      {
        RefusedPasskeyHosts = ["a.example.test", "b.example.test", "c.example.test"]
      };

      List<AuthenticationSetupChecklistItem> rows = AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring);
      rows.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyHostNotAllowed]);
      rows[0].Text.ShouldBe(
        "This site was reached at a.example.test, b.example.test and c.example.test, which are not set up for passkeys, so nobody can sign in with a passkey there.");
      return Task.CompletedTask;
    }

    public static Task SightingsKeepAtMostCapacityDistinctHosts()
    {
      PasskeyHostSightings passkeyHostSightings = new();
      for (int index = 0; index < PasskeyHostSightings.Capacity + 4; index++)
      {
        passkeyHostSightings.Refused($"host-{index}.example.test");
        passkeyHostSightings.Refused($"HOST-{index}.example.test");
      }

      passkeyHostSightings.Refused(" ");
      passkeyHostSightings.Refused(null);
      passkeyHostSightings.RefusedHosts.Count.ShouldBe(PasskeyHostSightings.Capacity);
      passkeyHostSightings.RefusedHosts[0].ShouldBe("host-0.example.test");
      return Task.CompletedTask;
    }

    private static async Task<List<AuthenticationSetupChecklistItem>> Read(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      PasskeyHostSightings passkeyHostSightings)
    {
      OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
        await new TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler(
            inMemorySiteSettingsStore,
            Unwired(),
            passkeyHostSightings,
            FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget)
          .Handle(new GetSiteSettings.Query(), default);
      result.IsT0.ShouldBeTrue();
      return result.AsT0.SetupChecklist;
    }

    private static IOptions<EntraAuthenticationOptions> Unwired() => Options.Create(new EntraAuthenticationOptions());
  }
}
