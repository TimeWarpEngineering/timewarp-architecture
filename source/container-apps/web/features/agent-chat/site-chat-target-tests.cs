#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include user-chat-target-harness-tests.cs
#:include ../../platform/authorization/caller-permission-check-fakes-tests.cs
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Site chat target: set, replace, clear, host precedence, and an audit line that omits the secret.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using OneOf;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using Microsoft.Extensions.Logging;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Architecture.Secrets;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class SiteChatTarget_Given_
  {
    private const string Secret = "xai-test-key-398-aaaa";
    private const string Replacement = "xai-test-key-398-bbbb";
    private const string HostSecret = "xai-host-key-398-hhhh";
    private const string SiteEndpoint = "https://llm.example.test/openai/v1";
    private const string SiteModel = "example-site-model";
    private static readonly PrincipalId SitePrincipalId = PrincipalId.From(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SiteChatTarget_Given_>();

    public static async Task Get_Should_KeepTheSetterAndGateTheFinalSurvivorName()
    {
      SiteChatTarget siteChatTarget = Create(new MemoryStore(), new ListLogger<SiteChatTarget>(), hostKey: null, development: true);
      (await siteChatTarget.SetAsync(SiteEndpoint, SiteModel, Secret, SitePrincipalId, CancellationToken.None)).IsT0.ShouldBeTrue();
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      PrincipalId middlePrincipalId = PrincipalId.New();
      PrincipalId finalPrincipalId = PrincipalId.New();
      foreach (PrincipalId principalId in new[] { SitePrincipalId, middlePrincipalId, finalPrincipalId })
      {
        await inMemoryPrincipalStore.AddPrincipalAsync(Principal.Create(PrincipalKind.Human, principalId));
      }

      InMemoryProfileStore inMemoryProfileStore = new();
      await inMemoryProfileStore.AddAsync(Profile.Create(ProfileId.From(finalPrincipalId.Value), "Grace", "en-US", "US", "system"));
      FixedCallerAccessor fixedCallerAccessor = new(new CurrentCaller(finalPrincipalId, finalPrincipalId, null));
      HumanPermissionGrants humanPermissionGrants = new();
      Application.GetChatTarget.Handler handler = new(fixedCallerAccessor, siteChatTarget, new ChatTargetTestHostEnvironment("Development"),
        inMemoryPrincipalStore, new ProfileDirectory(inMemoryProfileStore),
        CallerPermissionCheckFactory.Create(fixedCallerAccessor, humanPermissionGrants, NoHeldAgentScopes.SharedNoHeldAgentScopes));
      GetChatTarget.Query query = new();
      (await handler.Handle(query, CancellationToken.None)).AsT0.SetterSurvivingAccount.ShouldBeNull();
      await inMemoryPrincipalStore.MergePrincipalAsync(SitePrincipalId, middlePrincipalId);
      await inMemoryPrincipalStore.MergePrincipalAsync(middlePrincipalId, finalPrincipalId);
      GetChatTarget.Response hiddenResponse = (await handler.Handle(query, CancellationToken.None)).AsT0;
      hiddenResponse.SetByPrincipalId.ShouldBe(SitePrincipalId);
      hiddenResponse.SetterSurvivingAccount.ShouldBe(new SurvivingAccount(finalPrincipalId, null));
      humanPermissionGrants.Grant(finalPrincipalId, PermissionIds.AdminProfilesRead);
      (await handler.Handle(query, CancellationToken.None)).AsT0.SetterSurvivingAccount.ShouldBe(new SurvivingAccount(finalPrincipalId, "Grace"));
    }

    public static async Task Set_Status_And_Resolve_Should_RoundTrip_And_Audit_Omits_The_Key()
    {
      MemoryStore memoryStore = new();
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(memoryStore, listLogger, hostKey: null, development: true);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> set = await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None);
      set.IsT0.ShouldBeTrue();
      set.AsT0.Configured.ShouldBeTrue();
      set.AsT0.CanChange.ShouldBeTrue();
      set.AsT0.ManagedByHost.ShouldBeFalse();
      set.AsT0.Suffix.ShouldBe("aaaa");
      set.AsT0.Endpoint.ShouldBe(SiteEndpoint);
      set.AsT0.Model.ShouldBe(SiteModel);
      set.AsT0.SetByPrincipalId.ShouldBe(SitePrincipalId);
      ChatTarget? resolvedChatTarget = await siteChatTarget.ResolveAsync(CancellationToken.None);
      resolvedChatTarget.ShouldNotBeNull();
      resolvedChatTarget.Endpoint.ShouldBe(SiteEndpoint);
      resolvedChatTarget.Model.ShouldBe(SiteModel);
      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBe(Secret);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> replaced =
        await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Replacement, SitePrincipalId, CancellationToken.None);
      replaced.IsT0.ShouldBeTrue();
      replaced.AsT0.Suffix.ShouldBe("bbbb");
      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBe(Replacement);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> cleared =
        await siteChatTarget.ClearAsync(SitePrincipalId, CancellationToken.None);
      cleared.IsT0.ShouldBeTrue();
      cleared.AsT0.Configured.ShouldBeFalse();
      cleared.AsT0.Suffix.ShouldBeNull();
      cleared.AsT0.Endpoint.ShouldBeNull();
      cleared.AsT0.Model.ShouldBeNull();
      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBeNull();

      string audit = string.Join('\n', listLogger.Lines);
      audit.ShouldContain("set");
      audit.ShouldContain("replace");
      audit.ShouldContain("clear");
      audit.ShouldContain(SitePrincipalId.Value.ToString("D"));
      audit.ShouldNotContain(Secret);
      audit.ShouldNotContain(Replacement);
      audit.ShouldNotContain("aaaa");
      audit.ShouldNotContain("bbbb");
      audit.ShouldNotContain(SiteEndpoint);
    }

    public static async Task Host_Key_Should_Win_And_Refuse_Writes()
    {
      MemoryStore memoryStore = new();
      await memoryStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, Secret).ToPayload(),
        ProtectedSecretSuffix.From(Secret),
        SitePrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(memoryStore, listLogger, HostSecret, development: false);

      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBe(HostSecret);
      OneOf<SiteChatTargetStatus, SharedProblemDetails> statusResult =
        await siteChatTarget.GetStatusAsync(CancellationToken.None);
      statusResult.IsT0.ShouldBeTrue();
      SiteChatTargetStatus siteChatTargetStatus = statusResult.AsT0;
      siteChatTargetStatus.ManagedByHost.ShouldBeTrue();
      siteChatTargetStatus.Configured.ShouldBeTrue();
      siteChatTargetStatus.CanChange.ShouldBeFalse();
      siteChatTargetStatus.Suffix.ShouldBeNull();
      siteChatTargetStatus.Endpoint.ShouldBe(AiChatDefaults.DefaultEndpoint);
      siteChatTargetStatus.Model.ShouldBe(AiChatDefaults.DefaultModel);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> set =
        await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Replacement, SitePrincipalId, CancellationToken.None);
      set.IsT1.ShouldBeTrue();
      set.AsT1.Status.ShouldBe(409);
      set.AsT1.Detail!.ShouldNotContain(Replacement);
      ChatTarget.FromPayload(await memoryStore.UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, CancellationToken.None))
        ?.ApiKey.ShouldBe(Secret);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> cleared =
        await siteChatTarget.ClearAsync(SitePrincipalId, CancellationToken.None);
      cleared.IsT1.ShouldBeTrue();
      cleared.AsT1.Status.ShouldBe(409);
      listLogger.Lines.ShouldBeEmpty();
    }

    public static async Task Missing_Storage_Should_Explain_The_Host_And_Not_Store()
    {
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(new UnavailableProtectedSecretStore(), listLogger, hostKey: null, development: false);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> statusResult =
        await siteChatTarget.GetStatusAsync(CancellationToken.None);
      statusResult.IsT0.ShouldBeTrue();
      SiteChatTargetStatus siteChatTargetStatus = statusResult.AsT0;
      siteChatTargetStatus.StorageAvailable.ShouldBeFalse();
      siteChatTargetStatus.CanChange.ShouldBeFalse();
      siteChatTargetStatus.Configured.ShouldBeFalse();

      OneOf<SiteChatTargetStatus, SharedProblemDetails> set =
        await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None);
      set.IsT1.ShouldBeTrue();
      set.AsT1.Status.ShouldBe(503);
      set.AsT1.Detail.ShouldNotBeNull();
      set.AsT1.Detail!.ShouldBe(AiChatDefaults.DeployedSetupHint);
      set.AsT1.Detail.ShouldNotContain("Admin → AI");
      set.AsT1.Detail.ShouldContain("AI__Endpoint");
      set.AsT1.Detail.ShouldContain("AI__Model");
      set.AsT1.Detail.ShouldContain("AI__ApiKey");
      set.AsT1.Detail.ShouldNotContain(Secret);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> cleared =
        await siteChatTarget.ClearAsync(SitePrincipalId, CancellationToken.None);
      cleared.IsT1.ShouldBeTrue();
      cleared.AsT1.Status.ShouldBe(503);
      cleared.AsT1.Detail.ShouldNotBeNull();
      cleared.AsT1.Detail!.ShouldNotContain("Admin → AI");
      listLogger.Lines.ShouldBeEmpty();

      SiteChatTarget developmentSiteChatTarget = Create(new UnavailableProtectedSecretStore(), new ListLogger<SiteChatTarget>(), hostKey: null, development: true);
      OneOf<SiteChatTargetStatus, SharedProblemDetails> developmentSet =
        await developmentSiteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None);
      developmentSet.IsT1.ShouldBeTrue();
      developmentSet.AsT1.Detail.ShouldBe(AiChatDefaults.SetupCommand);
      developmentSet.AsT1.Detail!.ShouldNotContain("Admin");
    }

    public static async Task Unreadable_Stored_Key_Should_Need_Replacement()
    {
      MemoryStore memoryStore = new();
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(memoryStore, listLogger, hostKey: null, development: true);
      (await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None)).IsT0.ShouldBeTrue();
      memoryStore.FailUnprotect = true;

      OneOf<SiteChatTargetStatus, SharedProblemDetails> statusResult =
        await siteChatTarget.GetStatusAsync(CancellationToken.None);
      statusResult.IsT0.ShouldBeTrue();
      statusResult.AsT0.Configured.ShouldBeFalse();
      statusResult.AsT0.NeedsReplacement.ShouldBeTrue();
      statusResult.AsT0.Suffix.ShouldBe("aaaa");
      statusResult.AsT0.CanChange.ShouldBeTrue();
      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBeNull();
    }

    public static async Task Storage_Failure_Should_Degrade_Ask_And_Return_503()
    {
      ThrowingStore throwingStore = new();
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(throwingStore, listLogger, hostKey: null, development: false);

      (await siteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBeNull();
      OneOf<SiteChatTargetStatus, SharedProblemDetails> status =
        await siteChatTarget.GetStatusAsync(CancellationToken.None);
      status.IsT1.ShouldBeTrue();
      status.AsT1.Status.ShouldBe(503);
      status.AsT1.Detail.ShouldNotBeNull();
      status.AsT1.Detail!.ShouldNotContain("Admin → AI");
      status.AsT1.Detail.ShouldNotContain(Secret);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> set =
        await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None);
      set.IsT1.ShouldBeTrue();
      set.AsT1.Status.ShouldBe(503);
      set.AsT1.Detail!.ShouldNotContain(Secret);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> cleared =
        await siteChatTarget.ClearAsync(SitePrincipalId, CancellationToken.None);
      cleared.IsT1.ShouldBeTrue();
      cleared.AsT1.Status.ShouldBe(503);

      string audit = string.Join('\n', listLogger.Lines);
      audit.ShouldContain(nameof(InvalidOperationException));
      audit.ShouldContain(nameof(TimeoutException));
      audit.ShouldNotContain(Secret);
      audit.ShouldNotContain("target set by");
      audit.ShouldNotContain("target clear by");

      SiteChatTarget hostedSiteChatTarget = Create(throwingStore, new ListLogger<SiteChatTarget>(), HostSecret, development: false);
      (await hostedSiteChatTarget.ResolveAsync(CancellationToken.None))?.ApiKey.ShouldBe(HostSecret);
      OneOf<SiteChatTargetStatus, SharedProblemDetails> hostStatus =
        await hostedSiteChatTarget.GetStatusAsync(CancellationToken.None);
      hostStatus.IsT0.ShouldBeTrue();
      hostStatus.AsT0.Configured.ShouldBeTrue();
      hostStatus.AsT0.ManagedByHost.ShouldBeTrue();
    }

    public static async Task Audit_Label_Should_Follow_The_Store_Write()
    {
      MemoryStore memoryStore = new() { ReportProtectedSecretWrite = ProtectedSecretWrite.Replaced };
      ListLogger<SiteChatTarget> listLogger = new();
      SiteChatTarget siteChatTarget = Create(memoryStore, listLogger, hostKey: null, development: true);

      (await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None)).IsT0.ShouldBeTrue();

      string audit = string.Join('\n', listLogger.Lines);
      audit.ShouldContain("target replace by");
      audit.ShouldNotContain("target set by");
      audit.ShouldNotContain(Secret);
    }

    public static async Task Invalid_Field_Should_Reject_The_Whole_Write_Without_Echoing_The_Key()
    {
      MemoryStore memoryStore = new();
      ScriptedProbe scriptedProbe = new();
      SiteChatTarget siteChatTarget = Create(memoryStore, new ListLogger<SiteChatTarget>(), hostKey: null, development: true, scriptedProbe);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> badEndpoint =
        await siteChatTarget.SetAsync("https://user:pass@llm.example.test/v1?x=1", SiteModel, Secret, SitePrincipalId, CancellationToken.None);
      OneOf<SiteChatTargetStatus, SharedProblemDetails> badModel =
        await siteChatTarget.SetAsync(SiteEndpoint, "has space", Secret, SitePrincipalId, CancellationToken.None);
      OneOf<SiteChatTargetStatus, SharedProblemDetails> badKey =
        await siteChatTarget.SetAsync(SiteEndpoint, SiteModel, "short", SitePrincipalId, CancellationToken.None);

      badEndpoint.IsT1.ShouldBeTrue();
      badEndpoint.AsT1.Status.ShouldBe(400);
      badEndpoint.AsT1.Detail!.ShouldBe(ChatTargetFields.EndpointMessage);
      badEndpoint.AsT1.Detail!.ShouldNotContain(Secret);
      badModel.AsT1.Detail.ShouldBe(ChatTargetFields.ModelMessage);
      badKey.AsT1.Detail.ShouldBe(ChatTargetFields.ApiKeyMessage);
      badKey.AsT1.Detail!.ShouldNotContain("short");
      scriptedProbe.Endpoints.ShouldBeEmpty();
      (await memoryStore.FindAsync(SiteChatTargetNames.Name, CancellationToken.None)).ShouldBeNull();
    }

    public static async Task Probe_Refusal_Should_Not_Save_And_The_Probe_Sees_The_Submitted_Endpoint()
    {
      MemoryStore memoryStore = new();
      ScriptedProbe scriptedProbe = new() { SharedProblemDetails = UserChatTargetProblems.ProviderRejected("The provider rejected the API key.") };
      SiteChatTarget siteChatTarget = Create(memoryStore, new ListLogger<SiteChatTarget>(), hostKey: null, development: true, scriptedProbe);

      OneOf<SiteChatTargetStatus, SharedProblemDetails> set =
        await siteChatTarget.SetAsync(SiteEndpoint + "/", SiteModel, Secret, SitePrincipalId, CancellationToken.None);

      set.IsT1.ShouldBeTrue();
      set.AsT1.Status.ShouldBe(400);
      scriptedProbe.Endpoints.ShouldBe([SiteEndpoint]);
      (await memoryStore.FindAsync(SiteChatTargetNames.Name, CancellationToken.None)).ShouldBeNull();
    }

    private static SiteChatTarget Create(
      IProtectedSecretStore protectedSecretStore,
      ListLogger<SiteChatTarget> listLogger,
      string? hostKey,
      bool development,
      ScriptedProbe? scriptedProbe = null) =>
      new(
        protectedSecretStore,
        scriptedProbe ?? new ScriptedProbe(),
        new ChatTargetTestMonitor(
          string.IsNullOrWhiteSpace(hostKey)
            ? new AiChatOptions { ApiKey = hostKey }
            : new AiChatOptions
            {
              ApiKey = hostKey,
              Endpoint = AiChatDefaults.DefaultEndpoint,
              Model = AiChatDefaults.DefaultModel
            }),
        new ChatTargetTestHostEnvironment(development ? "Development" : "Production"),
        listLogger);

    private sealed class ScriptedProbe : IChatTargetProbe
    {
      public SharedProblemDetails? SharedProblemDetails { get; init; }

      public List<string> Endpoints { get; } = [];

      public Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(string endpoint, string apiKey, CancellationToken cancellationToken)
      {
        _ = apiKey;
        cancellationToken.ThrowIfCancellationRequested();
        Endpoints.Add(endpoint);
        return Task.FromResult<OneOf<bool, SharedProblemDetails>>(
          SharedProblemDetails is null ? true : SharedProblemDetails);
      }
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
      public List<string> Lines { get; } = [];

      public IDisposable BeginScope<TState>(TState state) where TState : notnull => new Noop();

      public bool IsEnabled(LogLevel logLevel) => true;

      public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
      {
        _ = logLevel;
        _ = eventId;
        _ = exception;
        Lines.Add(formatter(state, exception));
      }

      private sealed class Noop : IDisposable
      {
        public void Dispose()
        {
        }
      }
    }

    private sealed class ThrowingStore : IProtectedSecretStore
    {
      public bool StorageAvailable => true;

      public Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken)
      {
        _ = name;
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("42P01: relation \"secrets.protected_secrets\" does not exist");
      }

      public Task<ProtectedSecretWrite> SetAsync(
        string name,
        string purpose,
        string plaintext,
        string suffix,
        PrincipalId setByPrincipalId,
        DateTimeOffset setAt,
        CancellationToken cancellationToken)
      {
        _ = name;
        _ = purpose;
        _ = plaintext;
        _ = setByPrincipalId;
        _ = setAt;
        cancellationToken.ThrowIfCancellationRequested();
        throw new TimeoutException("Npgsql timeout");
      }

      public Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
      {
        _ = name;
        _ = purpose;
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("42P01: relation \"secrets.protected_secrets\" does not exist");
      }

      public Task<bool> ClearAsync(string name, CancellationToken cancellationToken)
      {
        _ = name;
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("DbException: connection refused");
      }
    }

    private sealed class MemoryStore : IProtectedSecretStore
    {
      private readonly Dictionary<string, (string Plaintext, ProtectedSecretRecord Record)> Rows = [];

      public bool StorageAvailable => true;

      public bool FailUnprotect { get; set; }

      public ProtectedSecretWrite? ReportProtectedSecretWrite { get; set; }

      public Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken)
      {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
          ? row.Record
          : null);
      }

      public Task<ProtectedSecretWrite> SetAsync(
        string name,
        string purpose,
        string plaintext,
        string suffix,
        PrincipalId setByPrincipalId,
        DateTimeOffset setAt,
        CancellationToken cancellationToken)
      {
        cancellationToken.ThrowIfCancellationRequested();
        bool inserted = !Rows.ContainsKey(name);
        Rows[name] = (plaintext, new ProtectedSecretRecord(
          name,
          purpose,
          suffix,
          setAt,
          setByPrincipalId));
        return Task.FromResult(ReportProtectedSecretWrite ?? (inserted ? ProtectedSecretWrite.Inserted : ProtectedSecretWrite.Replaced));
      }

      public Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
      {
        cancellationToken.ThrowIfCancellationRequested();
        if (FailUnprotect
          || !Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
          || !string.Equals(row.Record.Purpose, purpose, StringComparison.Ordinal))
        {
          return Task.FromResult<string?>(null);
        }

        return Task.FromResult<string?>(row.Plaintext);
      }

      public Task<bool> ClearAsync(string name, CancellationToken cancellationToken)
      {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Rows.Remove(name));
      }
    }
  }
}
