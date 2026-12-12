#region Purpose
// Profile write of the signed-in user's chat target. The response does not echo the key.
#endregion

#region Design
// PUT replaces the stored target (endpoint, model, key). A retry stores the same secret again,
// so this is IIdempotentCommand. The request body is the only place the key appears. Validation
// checks all three fields with ChatTargetFields and rejects the whole write when any fails: the
// key bound keeps the stored suffix from being the whole secret, the endpoint is an absolute https
// URL with no userinfo, query, or fragment, and the model has no spaces. The service
// trims, drops the endpoint's trailing slash, and probes the provider before it stores. profile.write. No agent-token scheme. A host key does not block this write.
// Validator: One rule per field. No message includes the submitted value.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.ProfileWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class SetUserChatTarget
{
  [ApiRoute("api/users/current/chat-target", HttpVerb.Put)]
  [NotAggregate("Grouped under profile for hosts; the key is a protected secret row (UserChatTarget), not Profile state.")]
  [Operation
  (
    "user-chat-target.set",
    Description = "Set or replace the current user's chat target.",
    Details = "The endpoint, model, and key. The key is not returned.",
    Group = "profile"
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
  public sealed class Response : UserChatTargetStatus
  {
    public Response(
      bool visible,
      AiByokMode aiByokMode,
      bool configured,
      bool needsReplacement,
      bool canChange,
      bool storageAvailable,
      bool supersededByHost,
      string? suffix,
      string? endpoint,
      string? model,
      string? hostEndpoint = null,
      string? hostModel = null)
      : base(visible, aiByokMode, configured, needsReplacement, canChange, storageAvailable, supersededByHost, suffix, endpoint, model, hostEndpoint, hostModel)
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
      visible: false,
      aiByokMode: AiByokMode.Allow,
      configured: false,
      needsReplacement: false,
      canChange: false,
      storageAvailable: false,
      supersededByHost: false,
      suffix: null,
      endpoint: null,
      model: null);
}
