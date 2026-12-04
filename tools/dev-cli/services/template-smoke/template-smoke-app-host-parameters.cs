#region Purpose
// AppHost appsettings.json parameter names and DNS-1123 label check for generated apps.
#endregion
#region Design
// Task 288: the appNameKebab derived symbol (template.json) rewrites the AppHost's committed
// k8s-namespace / helm-release-name / registry-repository to the app's DNS-1123 kebab name. The
// template engine cannot fail generation on an invalid label, so the assert that uses this check is
// the loud failure.
#endregion

namespace DevCli.Services;

internal static partial class TemplateSmokeAppHostParameters
{
  public const string AppHostAppSettingsRelativePath = "source/container-apps/aspire/projects/aspire-app-host/appsettings.json";

  public static readonly string[] AppNameKebabParameters = ["k8s-namespace", "helm-release-name", "registry-repository"];

  [GeneratedRegex("^[a-z0-9]([-a-z0-9]{0,61}[a-z0-9])?$")]
  private static partial Regex DnsLabel();

  public static bool IsDnsLabel(string value) => DnsLabel().IsMatch(value);
}
