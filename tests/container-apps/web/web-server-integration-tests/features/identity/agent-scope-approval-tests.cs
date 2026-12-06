#region Purpose
// Issuance accepts only admin-approved agent scopes, with identity:read always allowed.
#endregion

#region Design
// Own host so a Developer role's agent scopes cannot leak into another class.
// A new agent has no effective role, so only identity:read succeeds even when Member
// carries other scopes. Role coverage assigns Developer (a product role the effective
// resolver keeps) and puts the feedback scopes on that role. Principal coverage writes
// IPrincipalAgentScopeStore directly. A mixed request is refused whole: no token, and the
// consumed challenge cannot be replayed.
#endregion

namespace AgentScopeApproval_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;

using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;

internal class Refuses_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Refuses_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task IdentityRead_Succeeds_And_FeedbackRead_NamesTheScope()
  {
    var allowedIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId allowedPrincipalId, OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> allowed, _) =
      await RegisterAndRequestAsync(allowedIntegrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    _ = allowedPrincipalId;
    allowed.IsT0.ShouldBeTrue("identity:read is approved for a new agent.");
    allowed.AsT0.Scopes.ShouldBe([AgentScopes.IdentityRead]);

    var refusedIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId refusedPrincipalId, OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> refused, CompleteAgentTokenIssuance.Command refusedCommand) =
      await RegisterAndRequestAsync(refusedIntegrationSoftwareAgentKey, [AgentScopes.FeedbackRead]);
    refused.IsT2.ShouldBeTrue();
    refused.AsT2.Status.ShouldBe(403);
    refused.AsT2.Title.ShouldBe("unapproved_scope");
    refused.AsT2.Detail.ShouldBe($"Unapproved scope(s): {AgentScopes.FeedbackRead}.");

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Credential credential = (await principalStore.ListCredentialsAsync(refusedPrincipalId)).Single();
    credential.LastUsedAt.ShouldBeNull("a refused issuance does not stamp last-used");

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> replay =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(refusedCommand, CancellationToken.None);
    replay.IsT2.ShouldBeTrue();
    replay.AsT2.Status.ShouldBe(400);
    replay.AsT2.Title.ShouldBe("Challenge invalid");
  }

  public static async Task RoleGrant_Allows_FeedbackRead()
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRoleStore roleScopesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    try
    {
      await roleScopesRoleStore.SetScopesForRoleAsync(
        RoleIds.DeveloperRoleId,
        [
          AgentScopes.FeedbackRead,
          AgentScopes.FeedbackNote,
          AgentScopes.FeedbackSeverity,
          AgentScopes.FeedbackStatus,
        ]);

      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (PrincipalId principalId, string keyId) = await RegisterAgentAsync(integrationSoftwareAgentKey);
      await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId]);

      OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> issued =
        await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead]);
      issued.IsT0.ShouldBeTrue("a role's agent scopes approve the request.");
      issued.AsT0.Scopes.ShouldBe([AgentScopes.FeedbackRead]);
    }
    finally
    {
      await roleScopesRoleStore.SetScopesForRoleAsync(RoleIds.DeveloperRoleId, []);
    }
  }

  public static async Task PrincipalGrant_Allows_Then_Removal_Refuses()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalId, string keyId) = await RegisterAgentAsync(integrationSoftwareAgentKey);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalAgentScopeStore grantsPrincipalAgentScopeStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalAgentScopeStore>();
    await grantsPrincipalAgentScopeStore.SetScopesAsync(principalId, [AgentScopes.FeedbackRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> issued =
      await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead]);
    issued.IsT0.ShouldBeTrue("a principal grant alone approves the scope.");
    issued.AsT0.Scopes.ShouldBe([AgentScopes.FeedbackRead]);

    await grantsPrincipalAgentScopeStore.SetScopesAsync(principalId, []);
    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> removed =
      await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead]);
    removed.IsT2.ShouldBeTrue();
    removed.AsT2.Status.ShouldBe(403);
    removed.AsT2.Title.ShouldBe("unapproved_scope");
    removed.AsT2.Detail.ShouldBe($"Unapproved scope(s): {AgentScopes.FeedbackRead}.");
  }

  public static async Task Mixed_Approved_And_Unapproved_Issues_No_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalId, string keyId) = await RegisterAgentAsync(integrationSoftwareAgentKey);
    await AgentScopeApprovals.ApproveAsync(
      WebTestServerApplication.WebApplicationHost.ServiceProvider,
      principalId,
      [AgentScopes.FeedbackRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> mixed =
      await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead, AgentScopes.DemoInvoke]);
    mixed.IsT2.ShouldBeTrue("one unapproved scope refuses the whole request.");
    mixed.AsT2.Status.ShouldBe(403);
    mixed.AsT2.Detail.ShouldBe($"Unapproved scope(s): {AgentScopes.DemoInvoke}.");

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> onlyApproved =
      await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead]);
    onlyApproved.IsT0.ShouldBeTrue();
    onlyApproved.AsT0.Scopes.ShouldBe([AgentScopes.FeedbackRead]);
    onlyApproved.AsT0.AccessToken.ShouldNotBeNullOrWhiteSpace();
  }

  public static async Task MemberScopes_Should_NotApproveARolelessAgent()
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRoleStore roleScopesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IEffectiveRolesResolver effectiveRolesResolver = asyncServiceScope.ServiceProvider.GetRequiredService<IEffectiveRolesResolver>();
    try
    {
      await roleScopesRoleStore.SetScopesForRoleAsync(RoleIds.MemberRoleId, [AgentScopes.FeedbackRead]);

      IntegrationSoftwareAgentKey integrationSoftwareAgentKey = new();
      (PrincipalId principalId, string keyId) = await RegisterAgentAsync(integrationSoftwareAgentKey);

      IReadOnlyList<RoleId> effective = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);
      effective.ShouldBeEmpty();

      OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> allowed =
        await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.IdentityRead]);
      allowed.IsT0.ShouldBeTrue("identity:read stays approved with no role.");
      allowed.AsT0.Scopes.ShouldBe([AgentScopes.IdentityRead]);

      OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> refused =
        await RequestAsync(integrationSoftwareAgentKey, keyId, [AgentScopes.FeedbackRead]);
      refused.IsT2.ShouldBeTrue();
      refused.AsT2.Status.ShouldBe(403);
      refused.AsT2.Title.ShouldBe("unapproved_scope");
      refused.AsT2.Detail.ShouldBe($"Unapproved scope(s): {AgentScopes.FeedbackRead}.");
    }
    finally
    {
      await roleScopesRoleStore.SetScopesForRoleAsync(RoleIds.MemberRoleId, []);
    }
  }

  private static async Task<(PrincipalId PrincipalId, OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> Result, CompleteAgentTokenIssuance.Command Command)> RegisterAndRequestAsync(
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    List<string> scopes)
  {
    (PrincipalId principalId, string keyId) = await RegisterAgentAsync(integrationSoftwareAgentKey);
    (OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result, CompleteAgentTokenIssuance.Command command) =
      await RequestWithCommandAsync(integrationSoftwareAgentKey, keyId, scopes);
    return (principalId, result, command);
  }

  private static async Task<(PrincipalId PrincipalId, string KeyId)> RegisterAgentAsync(IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(WebTestServerApplication, integrationSoftwareAgentKey);

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registered =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(
        new CompleteAgentKeyRegistration.Command
        {
          PublicKey = publicKey,
          Challenge = challenge,
          Signature = signature,
        },
        CancellationToken.None);
    registered.IsT0.ShouldBeTrue("Agent key registration setup should succeed.");
    return (registered.AsT0.PrincipalId, registered.AsT0.KeyId);
  }

  private static async Task<OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails>> RequestAsync(
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    string keyId,
    List<string> scopes)
  {
    (OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result, _) =
      await RequestWithCommandAsync(integrationSoftwareAgentKey, keyId, scopes);
    return result;
  }

  private static async Task<(OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> Result, CompleteAgentTokenIssuance.Command Command)> RequestWithCommandAsync(
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    string keyId,
    List<string> scopes)
  {
    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> started =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    started.IsT0.ShouldBeTrue();
    byte[] challenge = Base64Url.DecodeFromChars(started.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);
    var command = new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = scopes,
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(command, CancellationToken.None);
    return (result, command);
  }
}
