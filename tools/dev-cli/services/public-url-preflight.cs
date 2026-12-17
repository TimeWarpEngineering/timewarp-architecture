#region Purpose
// Decides the one line `dev run` prints about a public name (Ingress:PublicUrl) in front of the ingress.
#endregion

#region Design
// Task 629. A public name in front of `dev run` is one setting, Ingress:PublicUrl in the AppHost
// user secrets: the AppHost adds that URL's host to web-server's allowed passkey hosts. dev run
// cannot see a refused passkey request (that happens in web-server, after launch), so it follows
// AiPreflight: before launch it reads the setting and prints one line. Set: the public URL, the
// passkey host it allows, and the proxy target (the pinned ingress http port, Ingress:HttpPort in
// the AppHost appsettings.Development.json) with the two forwarded headers. Unset: the one-line
// command and the readme section name. Not an absolute URL: a warning and the command.
// dev-cli does not reference web contracts. The key and the AppHost user-secrets id duplicate
// PasskeyHostDefaults (source/container-apps/web/features/identity/passkey-host-contracts.cs);
// public-url-preflight-tests checks both against that source. Generation replaces the id with the
// app's own (template.json guids, task 622).
// The environment variable Ingress__PublicUrl wins over user secrets, as in the AppHost. The
// secrets list prints `Key = Value`, the shape AiPreflight reads; only this key's value is used.
// The URL is not a secret and is printed. The host check matches the AppHost's
// IngressResource.PublicPasskeyHost: only a DNS host name that is not localhost is a passkey host.
// An IP literal adds none, since WebAuthnOptionsValidator rejects it and web-server would not start.
// A secrets list that fails (non-zero exit, timeout, throw) while Ingress__PublicUrl is unset is
// UnreadableSecretsReport: a warning that the store was not read, plus the command. It is never
// reported as an unset name (task 629 review round 1 M1, the split AiPreflight.WarningLead makes).
#endregion

namespace DevCli.Services;

internal static class PublicUrlPreflight
{
  internal const string PublicUrlName = "Ingress:PublicUrl";

  internal const string PublicUrlEnvironmentVariable = "Ingress__PublicUrl";

  internal const string AppHostUserSecretsId = "a3d4de92-958f-4e04-b927-9d7605bee60e";

  internal const string AppHostDevelopmentSettingsFile =
    "source/container-apps/aspire/projects/aspire-app-host/appsettings.Development.json";

  internal const string ReadmeSection = "Put a public name in front of `dev run`";

  internal const string HostPlaceholder = "<public host>";

  internal static string SetupCommand(string host) =>
    "dotnet user-secrets set \"" + PublicUrlName + "\" \"https://" + host + "\" --id " + AppHostUserSecretsId;

  internal static string? ReadPublicUrl(string? environmentValue, string? secretsList)
  {
    if (!string.IsNullOrWhiteSpace(environmentValue))
    {
      return environmentValue.Trim();
    }

    if (string.IsNullOrWhiteSpace(secretsList))
    {
      return null;
    }

    foreach (string line in secretsList.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
      int separator = line.IndexOf(" = ", StringComparison.Ordinal);
      if (separator > 0 && string.Equals(line[..separator].Trim(), PublicUrlName, StringComparison.OrdinalIgnoreCase))
      {
        string value = line[(separator + 3)..].Trim();
        return value.Length == 0 ? null : value;
      }
    }

    return null;
  }

  internal static int? ReadHttpPort(string? appSettingsJson)
  {
    if (string.IsNullOrWhiteSpace(appSettingsJson))
    {
      return null;
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(appSettingsJson, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
      return jsonDocument.RootElement.TryGetProperty("Ingress", out JsonElement ingress)
        && ingress.TryGetProperty("HttpPort", out JsonElement httpPort)
        && httpPort.TryGetInt32(out int port)
        ? port
        : null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  internal static string? PasskeyHost(string? publicUrl)
  {
    if (string.IsNullOrWhiteSpace(publicUrl) || !Uri.TryCreate(publicUrl.Trim(), UriKind.Absolute, out Uri? publicUri))
    {
      return null;
    }

    string host = publicUri.IdnHost;
    return publicUri.HostNameType != UriHostNameType.Dns
      || string.IsNullOrEmpty(host)
      || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
      ? null
      : host;
  }

  internal static (string Line, bool Warning) UnreadableSecretsReport(string reason) =>
    ($"Warning: could not read the AppHost user secrets, so dev run cannot tell whether {PublicUrlName} is set ({reason}). "
      + $"To put a public name in front of dev run (readme: {ReadmeSection}): {SetupCommand(HostPlaceholder)}", true);

  internal static (string Line, bool Warning) Report(string? publicUrl, int? httpPort)
  {
    if (string.IsNullOrWhiteSpace(publicUrl))
    {
      return ("No public name. To put one in front of dev run (readme: " + ReadmeSection + "): " + SetupCommand(HostPlaceholder), false);
    }

    if (PasskeyHost(publicUrl) is not { } host)
    {
      return ($"Warning: {PublicUrlName} \"{publicUrl}\" is not an absolute URL with a public DNS host name, so no passkey host is added. Set it like this: {SetupCommand(HostPlaceholder)}", true);
    }

    string target = httpPort is { } port ? $"http://localhost:{port}" : "the ingress http endpoint";
    return ($"Public name: {publicUrl}. Passkeys are allowed at {host}. Point the proxy at {target} and forward X-Forwarded-Proto and X-Forwarded-Host.", false);
  }
}
