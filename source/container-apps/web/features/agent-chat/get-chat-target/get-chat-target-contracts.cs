#region Purpose
// Admin read of the site chat target status. The key is not in the response.
#endregion

#region Design
// settings.write, same gate as Admin → Authentication. settings.read stays self-service and does
// not see this. Identity-session and mock-identity-session only: an agent token must not read
// even the suffix. IQuery. The mock factory is an empty unconfigured status so offline Admin → AI
// renders the host-only explanation.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class GetChatTarget
{
  [ApiRoute("api/admin/ai/chat-target", HttpVerb.Get)]
  [Operation
  (
    "chat-target.get",
    Description = "Read whether the site chat target is configured.",
    Details = "No parameters. The caller is the authenticated admin.",
    Group = "admin.ai"
  )]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  [Description("Status only.")]
  public sealed class Response : ChatTargetStatus
  {
    [Description("Final surviving account for a merged key setter.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SurvivingAccount? SetterSurvivingAccount { get; }

    public Response(
      bool managedByHost,
      bool configured,
      bool storageAvailable,
      bool canChange,
      bool needsReplacement,
      string? suffix,
      string? endpoint,
      string? model,
      DateTimeOffset? setAt,
      PrincipalId? setByPrincipalId,
      string setupHint,
      SurvivingAccount? setterSurvivingAccount = null)
      : base(managedByHost, configured, storageAvailable, canChange, needsReplacement, suffix, endpoint, model, setAt, setByPrincipalId, setupHint)
    {
      SetterSurvivingAccount = setterSurvivingAccount;
    }
  }

  public sealed class Validator : AbstractValidator<Query>;

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(
      managedByHost: false,
      configured: false,
      storageAvailable: false,
      canChange: false,
      needsReplacement: false,
      suffix: null,
      endpoint: null,
      model: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint);
}
