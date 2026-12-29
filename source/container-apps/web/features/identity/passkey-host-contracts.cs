#region Purpose
// The "this host is not set up for passkeys" problem shape and the sign-in message built from it.
#endregion

#region Design
// Task 629. The server refuses a passkey ceremony on a host outside both WebAuthnOptions.Sites and AllowedRpIds
// with the fixed "Host not allowed" problem (WebAuthnRelyingPartySelection). That problem never
// carries the request host (no reflection of a forged Host into a response body). It carries
// HostNotAllowedProblemType so the SPA can recognize it, and in Development the
// DevelopmentExtension flag. The SPA names the host it is on itself (NavigationManager), which is
// the browser's host and so the public name a proxy sent it, and builds the message here. Outside
// Development the message names no setting and no id.
// One setting, Ingress:PublicUrl in the AppHost user secrets, allows a public name in front of
// `dev run` (the AppHost passes its host to web-server). AppHostUserSecretsId is the AppHost
// csproj's UserSecretsId so --id works from any directory. Generation replaces it with the app's
// own, as in the csproj (template.json guids, task 622). dev-cli duplicates the key and the id
// (it must not reference this assembly); PublicUrlPreflight in tools/dev-cli is that copy.
// IsDevelopment accepts a bool or a JSON true, because the SPA reads Extensions values back as
// JsonElement after deserializing.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public static class PasskeyHostDefaults
{
  public const string PublicUrlKey = "Ingress:PublicUrl";

  public const string AppHostUserSecretsId = "a3d4de92-958f-4e04-b927-9d7605bee60e";

  public const string HostNotAllowedProblemType = "urn:timewarp:problem:passkey-host-not-allowed";

  public const string DevelopmentExtension = "development";

  public static string SetupCommand(string host) =>
    "dotnet user-secrets set \"" + PublicUrlKey + "\" \"https://" + Guard.Against.NullOrWhiteSpace(host) + "\" --id " + AppHostUserSecretsId;

  public static string NotAllowedTitle(string host) =>
    "Passkeys are not set up for " + Guard.Against.NullOrWhiteSpace(host);

  public static string NotAllowedBody(string host, bool development) =>
    development
      ? "This site was reached at " + Guard.Against.NullOrWhiteSpace(host) + ", which is not set up for passkeys. Set "
        + PublicUrlKey + " in the AppHost user secrets, then restart dev run:\n" + SetupCommand(host)
      : "This site was reached at " + Guard.Against.NullOrWhiteSpace(host)
        + ", which is not set up for passkeys. Sign in from an address that is, or ask the site administrator to allow this one.";

  public static bool IsHostNotAllowed(SharedProblemDetails sharedProblemDetails) =>
    string.Equals(Guard.Against.Null(sharedProblemDetails).Type, HostNotAllowedProblemType, StringComparison.Ordinal);

  public static bool IsDevelopment(SharedProblemDetails sharedProblemDetails) =>
    Guard.Against.Null(sharedProblemDetails).Extensions.TryGetValue(DevelopmentExtension, out object? value)
    && value switch
    {
      bool flag => flag,
      System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.True } => true,
      _ => false
    };
}
