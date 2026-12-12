#region Purpose
// Profile list of model ids from GET {endpoint}/models. Never returns an API key.
#endregion

#region Design
// POST because the body may carry a newly pasted key. When ApiKey is omitted, the handler uses
// the stored user key only if the requested Endpoint matches that stored target. profile.write.
// No agent-token scheme. ICommand: the verb is POST; nothing is persisted. The handler still
// refuses Off. Validator: Endpoint required. ApiKey optional; when present it must pass ChatTargetFields.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.ProfileWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class ListUserChatTargetModels
{
  [ApiRoute("api/users/current/chat-target/models", HttpVerb.Post)]
  [NotAggregate("Grouped under profile for hosts; the list reads the protected secret row (UserChatTarget), not Profile state.")]
  [Operation
  (
    "user-chat-target.list-models",
    Description = "List models from an OpenAI-compatible endpoint for the current user's chat target.",
    Details = "Uses the pasted API key, or the stored user key when the endpoint matches. The key is not returned.",
    Group = "profile"
  )]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Base URL of an OpenAI-compatible chat-completions API. Required.")]
    public string Endpoint { get; set; } = null!;

    [Description("API key to send to the provider. Optional when the stored personal target uses this endpoint.")]
    public string? ApiKey { get; set; }
  }

  [Description("Model ids from the provider, or a message when the list could not be loaded.")]
  public sealed class Response
  {
    [Description("Sorted unique model ids. Empty when the provider listed none or does not support /models.")]
    public IReadOnlyList<string> Models { get; }

    [Description("Why the list is empty when the provider did not return models. Null on a successful list.")]
    public string? Message { get; }

    public Response(IReadOnlyList<string> models, string? message)
    {
      ArgumentNullException.ThrowIfNull(models);
      Models = models;
      Message = message;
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
      RuleFor(command => command.ApiKey)
        .Must(ChatTargetFields.IsAcceptableApiKey)
        .WithMessage(ChatTargetFields.ApiKeyMessage)
        .When(command => !string.IsNullOrWhiteSpace(command.ApiKey));
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response([], ChatTargetModelListCopy.NotSupported);
}
