#region Purpose
// Name, Data Protection purpose, and accepted length of the site xAI API key.
#endregion

#region Design
// The purpose is specific to this secret. dotnet new rewrites the TimeWarp.Architecture literal
// with the generated app's name, same as the Data Protection application name, so two apps do not
// share a purpose string. Task 399 uses a different name and purpose on the same store. The
// minimum length keeps the stored suffix (four characters) from being the whole secret. The
// validator and the write path both call IsAcceptable so a suffix cannot leak the secret.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[Description("Identity and bounds of the site xAI API key.")]
public static class SiteXaiApiKeyNames
{
  public const string Name = "site.xai.api-key";

  public const string Purpose = "TimeWarp.Architecture.XaiApiKey";

  public const int MinimumLength = 8;

  public const int MaximumLength = 512;

  public static bool IsAcceptable(string? apiKey)
  {
    if (string.IsNullOrWhiteSpace(apiKey))
    {
      return false;
    }

    string trimmed = apiKey.Trim();
    return trimmed.Length is >= MinimumLength and <= MaximumLength
      && !trimmed.Any(char.IsWhiteSpace);
  }
}
