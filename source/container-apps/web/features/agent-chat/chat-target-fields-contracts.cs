#region Purpose
// Accepted shape of a chat target's endpoint, model, and API key, shared by the validators and the write path.
#endregion

#region Design
// The contract validators and the site and user services call the same checks, so a caller that
// skips the mediator still cannot store a target the validator would refuse. The key bound keeps
// the stored suffix (four characters) from being the whole secret. An endpoint is an absolute https
// URI with no userinfo, query, or fragment; NormalizeEndpoint trims it and drops trailing slashes so
// "{endpoint}/models" and the stored value agree. Host-tier AI:Endpoint is not checked here. None of
// the messages echo a value. Private and loopback addresses are refused later at connect time.
// IsAcceptableEndpoint: Checks the trimmed text; a trailing slash is allowed and removed on save.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class ChatTargetFields
{
  public const int ApiKeyMinimumLength = 8;

  public const int ApiKeyMaximumLength = 512;

  public const int ModelMaximumLength = 128;

  public const string ApiKeyMessage = "Enter the API key (8 to 512 characters, no spaces).";

  public const string EndpointMessage =
    "Enter the endpoint as an absolute https URL with no user name, query, or fragment.";

  public const string ModelMessage = "Enter the model id (1 to 128 characters, no spaces).";

  public static bool IsAcceptableApiKey(string? apiKey)
  {
    if (string.IsNullOrWhiteSpace(apiKey))
    {
      return false;
    }

    string trimmed = apiKey.Trim();
    return trimmed.Length is >= ApiKeyMinimumLength and <= ApiKeyMaximumLength
      && !trimmed.Any(char.IsWhiteSpace);
  }

  public static bool IsAcceptableModel(string? model)
  {
    if (string.IsNullOrWhiteSpace(model))
    {
      return false;
    }

    string trimmed = model.Trim();
    return trimmed.Length <= ModelMaximumLength && !trimmed.Any(char.IsWhiteSpace);
  }

  public static bool IsAcceptableEndpoint(string? endpoint)
  {
    if (string.IsNullOrWhiteSpace(endpoint))
    {
      return false;
    }

    string trimmed = endpoint.Trim();
    if (trimmed.Contains('?', StringComparison.Ordinal)
      || trimmed.Contains('#', StringComparison.Ordinal)
      || trimmed.Any(char.IsWhiteSpace))
    {
      return false;
    }

    if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
    {
      return false;
    }

    return uri.Scheme == Uri.UriSchemeHttps
      && uri.UserInfo.Length == 0
      && uri.Host.Length > 0;
  }

  public static string NormalizeEndpoint(string endpoint)
  {
    ArgumentNullException.ThrowIfNull(endpoint);
    return endpoint.Trim().TrimEnd('/');
  }

  public static bool IsAcceptable(string? endpoint, string? model, string? apiKey) =>
    IsAcceptableEndpoint(endpoint) && IsAcceptableModel(model) && IsAcceptableApiKey(apiKey);
}
