#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include user-chat-target-harness-tests.cs

#region Purpose
// Per-user chat target: policy ladder, isolation, validation, and a log line that omits the secret.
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
  using TimeWarp.Architecture.Secrets;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class UserChatTarget_Given_
  {
    private const string UserSecret = "xai-user-key-399-aaaa";
    private const string OtherSecret = "xai-user-key-399-bbbb";
    private const string SiteSecret = "xai-site-key-399-ssss";
    private const string HostSecret = "xai-host-key-399-hhhh";
    private const string UserEndpoint = "https://user-llm.example.test/v1";
    private const string UserModel = "example-user-model";
    private static readonly PrincipalId UserAPrincipalId = ChatTargetTestHarness.UserAPrincipalId;
    private static readonly PrincipalId UserBPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UserChatTarget_Given_>();

    public static async Task Host_Wins_Even_When_Required_And_Both_Other_Keys_Exist()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, HostSecret, AiByokMode.Required);
      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedChatTarget resolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      resolvedChatTarget.ApiKey.ShouldBe(HostSecret);
      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Host);
      resolvedChatTarget.AiByokMode.ShouldBe(AiByokMode.Required);
    }

    public static async Task Required_Ignores_The_Site_Key()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Required);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedChatTarget resolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      resolvedChatTarget.ApiKey.ShouldBeNull();
      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.None);
    }

    public static async Task Allow_Uses_The_User_Key_Then_The_Site_Key()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);
      ResolvedChatTarget siteResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      siteResolvedChatTarget.ApiKey.ShouldBe(SiteSecret);
      siteResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Site);

      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      ResolvedChatTarget userResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      userResolvedChatTarget.ApiKey.ShouldBe(UserSecret);
      userResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.User);
    }

    public static async Task Off_Ignores_The_User_Key()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Off);
      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedChatTarget resolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      resolvedChatTarget.ApiKey.ShouldBe(SiteSecret);
      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Site);
      resolvedChatTarget.AiByokMode.ShouldBe(AiByokMode.Off);
    }

    public static async Task Policy_Change_Is_Visible_On_The_Next_Resolve()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);

      ResolvedChatTarget allowResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      await chatTargetTestHarness.SetModeAsync(AiByokMode.Off);
      ResolvedChatTarget offResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      await chatTargetTestHarness.SetModeAsync(AiByokMode.Required);
      ResolvedChatTarget requiredResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      allowResolvedChatTarget.ApiKey.ShouldBe(UserSecret);
      offResolvedChatTarget.ApiKey.ShouldBe(SiteSecret);
      requiredResolvedChatTarget.ApiKey.ShouldBe(UserSecret);
      requiredResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.User);
    }

    public static async Task User_A_Purpose_Does_Not_Open_User_B()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      (await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      (await chatTargetTestHarness.UserChatTarget.SetAsync(UserBPrincipalId, UserEndpoint, UserModel, OtherSecret, CancellationToken.None)).IsT0.ShouldBeTrue();

      string? crossed = await chatTargetTestHarness.ChatTargetTestStore.UnprotectAsync(
        UserChatTargetNames.NameFor(UserAPrincipalId),
        UserChatTargetNames.PurposeFor(UserBPrincipalId),
        CancellationToken.None);
      ChatTarget? ownChatTarget = (await chatTargetTestHarness.UserChatTarget.ReadAsync(UserAPrincipalId, CancellationToken.None)).AsT0.ChatTarget;
      ChatTarget? otherChatTarget = (await chatTargetTestHarness.UserChatTarget.ReadAsync(UserBPrincipalId, CancellationToken.None)).AsT0.ChatTarget;

      crossed.ShouldBeNull();
      ownChatTarget.ShouldNotBeNull();
      ownChatTarget.ApiKey.ShouldBe(UserSecret);
      ownChatTarget.Endpoint.ShouldBe(UserEndpoint);
      ownChatTarget.Model.ShouldBe(UserModel);
      otherChatTarget.ShouldNotBeNull();
      otherChatTarget.ApiKey.ShouldBe(OtherSecret);
    }

    public static async Task Rejected_Key_Is_Not_Stored_And_The_Detail_Omits_It()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      chatTargetTestHarness.ChatTargetTestProbe.SharedProblemDetails = UserChatTargetProblems.ProviderRejected("The provider rejected the API key.");

      OneOf<UserChatTargetStatus, SharedProblemDetails> result =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(400);
      result.AsT1.Detail.ShouldNotBeNull();
      result.AsT1.Detail!.ShouldNotContain(UserSecret);
      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(UserChatTargetNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Unreachable_Probe_Does_Not_Save()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      chatTargetTestHarness.ChatTargetTestProbe.SharedProblemDetails = UserChatTargetProblems.ProviderUnreachable();

      OneOf<UserChatTargetStatus, SharedProblemDetails> result =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
      result.AsT1.Detail.ShouldBe("The provider could not be reached. Nothing was saved.");
      result.AsT1.Detail!.ShouldNotContain(UserSecret);
      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(UserChatTargetNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Delete_Removes_Only_That_Users_Row()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      (await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      (await chatTargetTestHarness.UserChatTarget.SetAsync(UserBPrincipalId, UserEndpoint, UserModel, OtherSecret, CancellationToken.None)).IsT0.ShouldBeTrue();
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);

      await chatTargetTestHarness.UserChatTarget.DeleteForPrincipalAsync(UserAPrincipalId, CancellationToken.None);

      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(UserChatTargetNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(UserChatTargetNames.NameFor(UserBPrincipalId), CancellationToken.None)).ShouldNotBeNull();
      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(SiteChatTargetNames.Name, CancellationToken.None)).ShouldNotBeNull();
    }

    public static async Task Off_Hides_Status_And_Refuses_The_Write()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Off);

      OneOf<UserChatTargetStatus, SharedProblemDetails> status =
        await chatTargetTestHarness.UserChatTarget.GetStatusAsync(UserAPrincipalId, CancellationToken.None);
      OneOf<UserChatTargetStatus, SharedProblemDetails> write =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None);

      status.IsT0.ShouldBeTrue();
      status.AsT0.Visible.ShouldBeFalse();
      status.AsT0.Suffix.ShouldBeNull();
      write.IsT1.ShouldBeTrue();
      write.AsT1.Status.ShouldBe(409);
      write.AsT1.Detail.ShouldBe("This site does not accept a personal chat API key.");
      (await chatTargetTestHarness.ChatTargetTestStore.FindAsync(UserChatTargetNames.NameFor(UserAPrincipalId), CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Audit_Line_Omits_The_Key()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, HostSecret, AiByokMode.Allow);

      OneOf<UserChatTargetStatus, SharedProblemDetails> saved =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, UserEndpoint, UserModel, UserSecret, CancellationToken.None);

      saved.IsT0.ShouldBeTrue();
      saved.AsT0.SupersededByHost.ShouldBeTrue();
      saved.AsT0.Suffix.ShouldBe("aaaa");
      saved.AsT0.Endpoint.ShouldBe(UserEndpoint);
      saved.AsT0.Model.ShouldBe(UserModel);
      saved.AsT0.HostEndpoint.ShouldBe(AiChatDefaults.DefaultEndpoint);
      saved.AsT0.HostModel.ShouldBe(AiChatDefaults.DefaultModel);
      chatTargetTestHarness.ChatTargetTestProbe.Endpoints.ShouldBe([UserEndpoint]);
      string audit = string.Join('\n', chatTargetTestHarness.ChatTargetTestLogger.Lines);
      audit.ShouldContain("set");
      audit.ShouldNotContain(UserSecret);
    }

    public static async Task Unreadable_Mode_Is_Logged_And_Does_Not_Use_The_Site_Key()
    {
      ChatTargetTestStore chatTargetTestStore = new();
      await chatTargetTestStore.SetAsync(
        UserChatTargetNames.NameFor(UserAPrincipalId),
        UserChatTargetNames.PurposeFor(UserAPrincipalId),
        new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, UserSecret).ToPayload(),
        ProtectedSecretSuffix.From(UserSecret),
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      await chatTargetTestStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, SiteSecret).ToPayload(),
        ProtectedSecretSuffix.From(SiteSecret),
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      ChatTargetTestLogger<ChatTargetResolver> chatTargetTestLogger = new();
      ChatTargetResolver chatTargetResolver = ResolverFor(chatTargetTestStore, hostKey: null, chatTargetTestLogger);

      ResolvedChatTarget resolvedChatTarget = await chatTargetResolver.ResolveAsync(CancellationToken.None);

      resolvedChatTarget.ApiKey.ShouldBe(UserSecret);
      resolvedChatTarget.AiByokMode.ShouldBe(AiByokMode.Required);
      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.User);
      string log = string.Join('\n', chatTargetTestLogger.Lines);
      log.ShouldContain("could not be read");
      log.ShouldNotContain(UserSecret);
      log.ShouldNotContain(SiteSecret);

      ChatTargetTestStore siteOnlyChatTargetTestStore = new();
      await siteOnlyChatTargetTestStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, SiteSecret).ToPayload(),
        ProtectedSecretSuffix.From(SiteSecret),
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      ChatTargetResolver siteChatTargetResolver = ResolverFor(siteOnlyChatTargetTestStore, hostKey: null, new ChatTargetTestLogger<ChatTargetResolver>());
      ResolvedChatTarget siteResolvedChatTarget = await siteChatTargetResolver.ResolveAsync(CancellationToken.None);
      siteResolvedChatTarget.ApiKey.ShouldBeNull();
      siteResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.None);
      siteResolvedChatTarget.AiByokMode.ShouldBe(AiByokMode.Required);

      ChatTargetTestLogger<ChatTargetResolver> hostChatTargetTestLogger = new();
      ChatTargetResolver hostChatTargetResolver = ResolverFor(chatTargetTestStore, HostSecret, hostChatTargetTestLogger);
      ResolvedChatTarget hostResolvedChatTarget = await hostChatTargetResolver.ResolveAsync(CancellationToken.None);
      hostResolvedChatTarget.ApiKey.ShouldBe(HostSecret);
      hostResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Host);
      string.Join('\n', hostChatTargetTestLogger.Lines).ShouldContain("could not be read");
    }

    public static async Task Resolver_Returns_The_Endpoint_And_Model_Of_The_Tier_It_Picks()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      await chatTargetTestHarness.StoreSiteAsync(new ChatTarget("https://site-llm.example.test/v1", "example-site-model", SiteSecret));

      ResolvedChatTarget siteResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, new ChatTarget(UserEndpoint + "/", UserModel, UserSecret));
      ResolvedChatTarget userResolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      ChatTargetTestHarness hostChatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, HostSecret, AiByokMode.Allow);
      await hostChatTargetTestHarness.StoreUserAsync(UserAPrincipalId, new ChatTarget(UserEndpoint, UserModel, UserSecret));
      ResolvedChatTarget hostResolvedChatTarget = await hostChatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      siteResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Site);
      siteResolvedChatTarget.Endpoint.ShouldBe("https://site-llm.example.test/v1");
      siteResolvedChatTarget.Model.ShouldBe("example-site-model");
      userResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.User);
      userResolvedChatTarget.Endpoint.ShouldBe(UserEndpoint);
      userResolvedChatTarget.Model.ShouldBe(UserModel);
      userResolvedChatTarget.ToString().ShouldNotContain(UserSecret);
      hostResolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.Host);
      hostResolvedChatTarget.Endpoint.ShouldBe(AiChatDefaults.DefaultEndpoint);
      hostResolvedChatTarget.Model.ShouldBe(AiChatDefaults.DefaultModel);
    }

    public static async Task Invalid_Endpoint_Rejects_The_Whole_Write_Before_The_Probe()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);

      OneOf<UserChatTargetStatus, SharedProblemDetails> write =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, "ftp://user-llm.example.test/v1", UserModel, UserSecret, CancellationToken.None);
      OneOf<UserChatTargetStatus, SharedProblemDetails> httpWrite =
        await chatTargetTestHarness.UserChatTarget.SetAsync(UserAPrincipalId, "http://user-llm.example.test/v1", UserModel, UserSecret, CancellationToken.None);

      write.IsT1.ShouldBeTrue();
      write.AsT1.Status.ShouldBe(400);
      write.AsT1.Detail.ShouldBe(ChatTargetFields.EndpointMessage);
      httpWrite.IsT1.ShouldBeTrue();
      httpWrite.AsT1.Detail.ShouldBe(ChatTargetFields.EndpointMessage);
      chatTargetTestHarness.ChatTargetTestProbe.Endpoints.ShouldBeEmpty();
      (await chatTargetTestHarness.UserChatTarget.ReadAsync(UserAPrincipalId, CancellationToken.None)).AsT0.ChatTarget.ShouldBeNull();
    }

    public static async Task Allow_Refuses_A_User_Storage_Failure()
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, AiByokMode.Allow);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);
      await chatTargetTestHarness.StoreUserAsync(UserAPrincipalId, UserSecret);
      chatTargetTestHarness.ChatTargetTestStore.FailingName = UserChatTargetNames.NameFor(UserAPrincipalId);

      ResolvedChatTarget resolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);
      OneOf<UserChatTargetStatus, SharedProblemDetails> status =
        await chatTargetTestHarness.UserChatTarget.GetStatusAsync(UserAPrincipalId, CancellationToken.None);

      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.None);
      chatTargetTestHarness.ChatTargetTestStore.SiteReads.ShouldBe(0);
      resolvedChatTarget.StorageSharedProblemDetails.ShouldNotBeNull().Status.ShouldBe(503);
      resolvedChatTarget.StorageSharedProblemDetails.Title.ShouldBe(ChatTargetProblems.StorageFailed().Title);
      status.AsT1.Status.ShouldBe(503);
      status.AsT1.Title.ShouldBe(ChatTargetProblems.StorageFailed().Title);
    }

    public static async Task Row_That_Is_Not_A_Chat_Target_Needs_Replacement_And_Is_Not_Used() =>
      await RefuseUnreadableAsync(AiByokMode.Required);

    public static async Task Allow_Refuses_An_Unreadable_User_Row() =>
      await RefuseUnreadableAsync(AiByokMode.Allow);

    private static async Task RefuseUnreadableAsync(AiByokMode aiByokMode)
    {
      ChatTargetTestHarness chatTargetTestHarness = await ChatTargetTestHarness.OpenAsync(UserAPrincipalId, hostKey: null, aiByokMode);
      await chatTargetTestHarness.StoreSiteAsync(SiteSecret);
      await chatTargetTestHarness.ChatTargetTestStore.SetAsync(
        UserChatTargetNames.NameFor(UserAPrincipalId),
        UserChatTargetNames.PurposeFor(UserAPrincipalId),
        UserSecret,
        ProtectedSecretSuffix.From(UserSecret),
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);

      OneOf<UserChatTargetStatus, SharedProblemDetails> status =
        await chatTargetTestHarness.UserChatTarget.GetStatusAsync(UserAPrincipalId, CancellationToken.None);
      ResolvedChatTarget resolvedChatTarget = await chatTargetTestHarness.ChatTargetResolver.ResolveAsync(CancellationToken.None);

      status.AsT0.Configured.ShouldBeFalse();
      status.AsT0.NeedsReplacement.ShouldBeTrue();
      status.AsT0.Endpoint.ShouldBeNull();
      resolvedChatTarget.ChatTargetOrigin.ShouldBe(ChatTargetOrigin.None);
      resolvedChatTarget.ApiKey.ShouldBeNull();
      resolvedChatTarget.NeedsReplacement.ShouldBeTrue();
      chatTargetTestHarness.ChatTargetTestStore.SiteReads.ShouldBe(0);
    }

    private static ChatTargetResolver ResolverFor(ChatTargetTestStore chatTargetTestStore, string? hostKey, ChatTargetTestLogger<ChatTargetResolver> chatTargetTestLogger)
    {
      ChatTargetTestMonitor chatTargetTestMonitor = new(ChatTargetTestHarness.HostOptions(hostKey));
      ChatTargetTestHostEnvironment chatTargetTestHostEnvironment = new("Production");
      UserChatTarget userChatTarget = new(chatTargetTestStore, new ChatTargetTestProbe(), chatTargetTestMonitor, chatTargetTestHostEnvironment, new ChatTargetTestLogger<UserChatTarget>());
      SiteChatTarget siteChatTarget = new(chatTargetTestStore, new ChatTargetTestProbe(), chatTargetTestMonitor, chatTargetTestHostEnvironment, new ChatTargetTestLogger<SiteChatTarget>());
      return new ChatTargetResolver(
        chatTargetTestMonitor,
        userChatTarget,
        siteChatTarget,
        new ThrowingSiteSettings(),
        new ChatTargetTestPrincipal(UserAPrincipalId),
        chatTargetTestLogger);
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
