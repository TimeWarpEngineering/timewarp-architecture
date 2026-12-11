#region Purpose
// Admin write of the site chat target. The response does not echo the key.
#endregion

#region Design
// PUT replaces the stored target (endpoint, model, key). A retry stores the same secret again,
// so this is IIdempotentCommand. The request body is the only place the key appears. Validation
// checks all three fields with ChatTargetFields and rejects the whole write when any fails: the
// key bound keeps the stored suffix from being the whole secret, the endpoint is an absolute http
// or https URL with no userinfo, query, or fragment, and the model has no spaces. The service
// trims, drops the endpoint's trailing slash, and probes the provider before it stores. settings.write. No agent-token scheme.
// Validator: One rule per field. No message includes the submitted value.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class SetChatTarget
{
  [ApiRoute("api/admin/ai/chat-target", HttpVerb.Put)]
  [Operation
  (
    "chat-target.set",
    Description = "Set or replace the site chat target.",
    Details = "The endpoint, model, and key. The key is not returned.",
    Group = "admin.ai"
  )]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Base URL of an OpenAI-compatible chat-completions API, such as https://api.x.ai/v1. Required.")]
    public string Endpoint { get; set; } = null!;

    [Description("Model id sent with each chat completion, such as grok-4.7. Required.")]
    public string Model { get; set; } = null!;

    [Description("The API key. Required. Not stored in the response.")]
    public string ApiKey { get; set; } = null!;
  }

  [Description("Status after the write. No key.")]
  public sealed class Response : ChatTargetStatus
  {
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
      string setupHint)
      : base(managedByHost, configured, storageAvailable, canChange, needsReplacement, suffix, endpoint, model, setAt, setByPrincipalId, setupHint)
    {
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Endpoint)
        .NotEmpty()
        .WithMessage(ChatTargetFields.EndpointMessage)
        .Must(ChatTargetFields.IsAcceptableEndpoint)
        .WithMessage(ChatTargetFields.EndpointMessage);
      RuleFor(command => command.Model)
        .NotEmpty()
        .WithMessage(ChatTargetFields.ModelMessage)
        .Must(ChatTargetFields.IsAcceptableModel)
        .WithMessage(ChatTargetFields.ModelMessage);
      RuleFor(command => command.ApiKey)
        .NotEmpty()
        .WithMessage(ChatTargetFields.ApiKeyMessage)
        .Must(ChatTargetFields.IsAcceptableApiKey)
        .WithMessage(ChatTargetFields.ApiKeyMessage);
    }
  }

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
