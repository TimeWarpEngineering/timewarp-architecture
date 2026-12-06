#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include user-xai-api-key-harness-tests.cs

#region Purpose
// Per-user xAI API key: policy ladder, isolation, validation, and a log line that omits the secret.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class UserXaiApiKey_Given_
  {
    private const string UserSecret = "xai-user-key-399-aaaa";
    private const string OtherSecret = "xai-user-key-399-bbbb";
    private const string SiteSecret = "xai-site-key-399-ssss";
    private const string HostSecret = "xai-host-key-399-hhhh";
    private static readonly PrincipalId UserAPrincipalId = XaiKeyTestHarness.UserAPrincipalId;
    private static readonly PrincipalId UserBPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UserXaiApiKey_Given_>();

    public static async Task Host_Wins_Even_When_Required_And_Both_Other_Keys_Exist()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, HostSecret, XaiByokMode.Required);
      await xaiKeyTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedXaiApiKey resolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);

      resolvedXaiApiKey.ApiKey.ShouldBe(HostSecret);
      resolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.Host);
      resolvedXaiApiKey.XaiByokMode.ShouldBe(XaiByokMode.Required);
    }

    public static async Task Required_Ignores_The_Site_Key()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Required);
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedXaiApiKey resolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);

      resolvedXaiApiKey.ApiKey.ShouldBeNull();
      resolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.None);
    }

    public static async Task Allow_Uses_The_User_Key_Then_The_Site_Key()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);
      ResolvedXaiApiKey siteResolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      siteResolvedXaiApiKey.ApiKey.ShouldBe(SiteSecret);
      siteResolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.Site);

      await xaiKeyTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      ResolvedXaiApiKey userResolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      userResolvedXaiApiKey.ApiKey.ShouldBe(UserSecret);
      userResolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.User);
    }

    public static async Task Off_Ignores_The_User_Key()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Off);
      await xaiKeyTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedXaiApiKey resolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);

      resolvedXaiApiKey.ApiKey.ShouldBe(SiteSecret);
      resolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.Site);
      resolvedXaiApiKey.XaiByokMode.ShouldBe(XaiByokMode.Off);
    }

    public static async Task Policy_Change_Is_Visible_On_The_Next_Resolve()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      await xaiKeyTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedXaiApiKey allowResolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      await xaiKeyTestHarness.SetModeAsync(XaiByokMode.Off);
      ResolvedXaiApiKey offResolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      await xaiKeyTestHarness.SetModeAsync(XaiByokMode.Required);
      ResolvedXaiApiKey requiredResolvedXaiApiKey = await xaiKeyTestHarness.XaiApiKeyResolver.ResolveAsync(CancellationToken.None);

      allowResolvedXaiApiKey.ApiKey.ShouldBe(UserSecret);
      offResolvedXaiApiKey.ApiKey.ShouldBe(SiteSecret);
      requiredResolvedXaiApiKey.ApiKey.ShouldBe(UserSecret);
      requiredResolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.User);
    }

    public static async Task User_A_Purpose_Does_Not_Open_User_B()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      (await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      (await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserBPrincipalId, OtherSecret, CancellationToken.None)).IsT0.ShouldBeTrue();

      string? crossed = await xaiKeyTestHarness.XaiKeyTestStore.UnprotectAsync(
        UserXaiApiKeyNames.NameFor(UserAPrincipalId),
        UserXaiApiKeyNames.PurposeFor(UserBPrincipalId),
        CancellationToken.None);
      string? own = await xaiKeyTestHarness.UserXaiApiKey.ReadAsync(UserAPrincipalId, CancellationToken.None);
      string? other = await xaiKeyTestHarness.UserXaiApiKey.ReadAsync(UserBPrincipalId, CancellationToken.None);

      crossed.ShouldBeNull();
      own.ShouldBe(UserSecret);
      other.ShouldBe(OtherSecret);
    }

    public static async Task Rejected_Key_Is_Not_Stored_And_The_Detail_Omits_It()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      xaiKeyTestHarness.XaiKeyTestProbe.SharedProblemDetails = UserXaiApiKeyProblems.ProviderRejected("xAI rejected the API key.");

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> result =
        await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(400);
      result.AsT1.Detail.ShouldNotBeNull();
      result.AsT1.Detail!.ShouldNotContain(UserSecret);
      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(UserXaiApiKeyNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Unreachable_Probe_Does_Not_Save()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      xaiKeyTestHarness.XaiKeyTestProbe.SharedProblemDetails = UserXaiApiKeyProblems.ProviderUnreachable();

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> result =
        await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
      result.AsT1.Detail.ShouldBe("xAI could not be reached. Nothing was saved.");
      result.AsT1.Detail!.ShouldNotContain(UserSecret);
      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(UserXaiApiKeyNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Delete_Removes_Only_That_Users_Row()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Allow);
      (await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      (await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserBPrincipalId, OtherSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      await xaiKeyTestHarness.StoreSiteAsync(SiteSecret);

      await xaiKeyTestHarness.UserXaiApiKey.DeleteForPrincipalAsync(UserAPrincipalId, CancellationToken.None);

      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(UserXaiApiKeyNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(UserXaiApiKeyNames.NameFor(UserBPrincipalId), CancellationToken.None)).ShouldNotBeNull();
      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(SiteXaiApiKeyNames.Name, CancellationToken.None)).ShouldNotBeNull();
    }

    public static async Task Off_Hides_Status_And_Refuses_The_Write()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, XaiByokMode.Off);

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> status =
        await xaiKeyTestHarness.UserXaiApiKey.GetStatusAsync(UserAPrincipalId, CancellationToken.None);
      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> write =
        await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None);

      status.IsT0.ShouldBeTrue();
      status.AsT0.Visible.ShouldBeFalse();
      status.AsT0.Suffix.ShouldBeNull();
      write.IsT1.ShouldBeTrue();
      write.AsT1.Status.ShouldBe(409);
      write.AsT1.Detail.ShouldBe("This site does not accept a personal xAI API key.");
      (await xaiKeyTestHarness.XaiKeyTestStore.FindAsync(UserXaiApiKeyNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Audit_Line_Omits_The_Key()
    {
      XaiKeyTestHarness xaiKeyTestHarness = await XaiKeyTestHarness.OpenAsync(UserAPrincipalId, HostSecret, XaiByokMode.Allow);

      OneOf<UserXaiApiKeyStatus, SharedProblemDetails> saved =
        await xaiKeyTestHarness.UserXaiApiKey.SetAsync(UserAPrincipalId, UserSecret, CancellationToken.None);

      saved.IsT0.ShouldBeTrue();
      saved.AsT0.SupersededByHost.ShouldBeTrue();
      saved.AsT0.Suffix.ShouldBe("aaaa");
      string audit = string.Join('\n', xaiKeyTestHarness.XaiKeyTestLogger.Lines);
      audit.ShouldContain("set");
      audit.ShouldNotContain(UserSecret);
    }

    public static async Task Unreadable_Mode_Is_Logged_And_Does_Not_Use_The_Site_Key()
    {
      XaiKeyTestStore xaiKeyTestStore = new();
      await xaiKeyTestStore.SetAsync(
        UserXaiApiKeyNames.NameFor(UserAPrincipalId),
        UserXaiApiKeyNames.PurposeFor(UserAPrincipalId),
        UserSecret,
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      await xaiKeyTestStore.SetAsync(
        SiteXaiApiKeyNames.Name,
        SiteXaiApiKeyNames.Purpose,
        SiteSecret,
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      XaiKeyTestLogger<XaiApiKeyResolver> xaiKeyTestLogger = new();
      XaiApiKeyResolver xaiApiKeyResolver = ResolverFor(xaiKeyTestStore, hostKey: null, xaiKeyTestLogger);

      ResolvedXaiApiKey resolvedXaiApiKey = await xaiApiKeyResolver.ResolveAsync(CancellationToken.None);

      resolvedXaiApiKey.ApiKey.ShouldBe(UserSecret);
      resolvedXaiApiKey.XaiByokMode.ShouldBe(XaiByokMode.Required);
      resolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.User);
      string log = string.Join('\n', xaiKeyTestLogger.Lines);
      log.ShouldContain("could not be read");
      log.ShouldNotContain(UserSecret);
      log.ShouldNotContain(SiteSecret);

      XaiKeyTestStore siteOnlyXaiKeyTestStore = new();
      await siteOnlyXaiKeyTestStore.SetAsync(
        SiteXaiApiKeyNames.Name,
        SiteXaiApiKeyNames.Purpose,
        SiteSecret,
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      XaiApiKeyResolver siteXaiApiKeyResolver = ResolverFor(siteOnlyXaiKeyTestStore, hostKey: null, new XaiKeyTestLogger<XaiApiKeyResolver>());
      ResolvedXaiApiKey siteResolvedXaiApiKey = await siteXaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      siteResolvedXaiApiKey.ApiKey.ShouldBeNull();
      siteResolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.None);
      siteResolvedXaiApiKey.XaiByokMode.ShouldBe(XaiByokMode.Required);

      XaiKeyTestLogger<XaiApiKeyResolver> hostXaiKeyTestLogger = new();
      XaiApiKeyResolver hostXaiApiKeyResolver = ResolverFor(xaiKeyTestStore, HostSecret, hostXaiKeyTestLogger);
      ResolvedXaiApiKey hostResolvedXaiApiKey = await hostXaiApiKeyResolver.ResolveAsync(CancellationToken.None);
      hostResolvedXaiApiKey.ApiKey.ShouldBe(HostSecret);
      hostResolvedXaiApiKey.XaiApiKeyOrigin.ShouldBe(XaiApiKeyOrigin.Host);
      string.Join('\n', hostXaiKeyTestLogger.Lines).ShouldContain("could not be read");
    }

    private static XaiApiKeyResolver ResolverFor(XaiKeyTestStore xaiKeyTestStore, string? hostKey, XaiKeyTestLogger<XaiApiKeyResolver> xaiKeyTestLogger)
    {
      XaiKeyTestMonitor xaiKeyTestMonitor = new(new XaiChatOptions { ApiKey = hostKey });
      XaiKeyTestHostEnvironment xaiKeyTestHostEnvironment = new("Production");
      UserXaiApiKey userXaiApiKey = new(xaiKeyTestStore, new XaiKeyTestProbe(), xaiKeyTestMonitor, xaiKeyTestHostEnvironment, new XaiKeyTestLogger<UserXaiApiKey>());
      SiteXaiApiKey siteXaiApiKey = new(xaiKeyTestStore, xaiKeyTestMonitor, xaiKeyTestHostEnvironment, new XaiKeyTestLogger<SiteXaiApiKey>());
      return new XaiApiKeyResolver(
        xaiKeyTestMonitor,
        userXaiApiKey,
        siteXaiApiKey,
        new ThrowingSiteSettings(),
        new XaiKeyTestPrincipal(PrincipalId.From(UserAPrincipalId)),
        xaiKeyTestLogger);
    }

    private sealed class ThrowingSiteSettings : ISiteSettingsStore
    {
      public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("settings unavailable");

      public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("settings unavailable");

      public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("settings unavailable");
    }
  }
}
