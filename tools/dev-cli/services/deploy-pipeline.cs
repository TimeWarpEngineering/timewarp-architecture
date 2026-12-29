#region Purpose
// Step order, skip text, and stop-on-failure text for the one-command `dev deploy`.
#endregion

#region Design
// Pure so dev-cli-tests can lock the order without Aspire, a cluster, or Azure (task 393).
// The order is publish, deploy, migrate, smoke. Migrate is omitted when the app has no
// database (PostgreSQL disabled). There is no per-step opt-out flag:
// `dev publish`, `dev deploy migrate`, and `dev open` remain the one-step verbs.
// The handler runs that list through RunAsync. Each step delegate returns an exit code.
// The first non-zero code stops the run, and later steps are not called.
// A failure names the verb that retries that step and does not imply a later step ran.
// Smoke is the two anonymous paths the Neon guide documents (web-server's own /alive in place of
// the ingress's /web-server/alive when web-server is the public aca app). It retries transport failures
// and HTTP 5xx inside a budget so a Neon wake-up or a scale-to-zero start can finish.
// SmokeAttemptTimeout is 90 seconds because a Neon cold start can spend most of one request inside it.
// It never requests /api/health. Secrets are not part of these strings.
// After smoke succeeds, FollowUpAfterSmoke says whether to open the browser.
// A temporary kubernetes port-forward does not call it. That path prints CompleteMessage,
// then TemporaryForwardStopped, which names `dev open`, and the forward is not left running.
// --no-browser prints the URL. --yes is not an input. The launcher is DeployBrowser.
#endregion

namespace DevCli.Services;

internal sealed record SmokeFollowUp(bool OpenBrowser, string Summary);

internal static class DeployPipeline
{
  internal const string Publish = "publish";
  internal const string Deploy = "deploy";
  internal const string Migrate = "migrate";
  internal const string Smoke = "smoke";

  internal static readonly string[] SmokePaths = ["/web-server/alive", "/api/identity/sign-in-methods"];

  internal static readonly string[] WebServerSmokePaths = ["/alive", "/api/identity/sign-in-methods"];

  internal static IReadOnlyList<string> SmokePathsFor(string publicApp) =>
    string.Equals(publicApp, DeployOperate.WebServerResourceName, StringComparison.Ordinal) ? WebServerSmokePaths : SmokePaths;

  internal static readonly TimeSpan SmokeBudget = TimeSpan.FromMinutes(4);

  internal static readonly TimeSpan SmokeDelay = TimeSpan.FromSeconds(5);

  internal static readonly TimeSpan SmokeAttemptTimeout = TimeSpan.FromSeconds(90);

  internal static string[] Steps(bool hasDatabase) =>
    hasDatabase ? [Publish, Deploy, Migrate, Smoke] : [Publish, Deploy, Smoke];

  internal static async Task<int> RunAsync(
    bool hasDatabase,
    Func<string, CancellationToken, Task<int>> runStep,
    CancellationToken cancellationToken)
  {
    foreach (string step in Steps(hasDatabase))
    {
      cancellationToken.ThrowIfCancellationRequested();
      int exitCode = await runStep(step, cancellationToken);
      if (exitCode != 0)
      {
        return exitCode;
      }
    }

    return 0;
  }

  internal static bool ShouldRetrySmoke(int? statusCode) => statusCode is null or >= 500;

  internal static string SmokeUrl(string baseUrl, string path) => baseUrl.TrimEnd('/') + path;

  internal static string SkipMigrateMessage(DeployTarget deployTarget) =>
    $"dev deploy: {deployTarget.Name} has no database (PostgreSQL disabled), so migrate is skipped.";

  internal static string WillPublishMissingMigrations(DeployTarget deployTarget, string path) =>
    $"No published migrations for {deployTarget.Name}: {path} does not exist. Publishing them now, then continuing: dev publish {deployTarget.Name}";

  internal static string FailureMessage(string step, DeployTarget deployTarget, int exitCode, IReadOnlyList<string>? attemptedPaths = null) => step switch
  {
    Publish => $"dev deploy: publish failed (exit {exitCode}). Nothing else ran. Re-run: dev publish {deployTarget.Name}",
    Deploy => $"dev deploy: aspire deploy failed (exit {exitCode}). Publish already finished. Re-run: dev deploy --target {deployTarget.Name}",
    Migrate => $"dev deploy: migrate failed (exit {exitCode}). Publish and deploy already finished. Re-run: dev deploy migrate --target {deployTarget.Name}",
    Smoke => $"dev deploy: smoke failed (exit {exitCode}). The deployment is up. "
      + (attemptedPaths is { Count: > 0 } ? $"Re-check {string.Join(" and ", attemptedPaths)}. " : "")
      + $"Re-run: dev deploy --target {deployTarget.Name}",
    _ => $"dev deploy: {step} failed (exit {exitCode}). Re-run: dev deploy --target {deployTarget.Name}",
  };

  internal static string StepBanner(string step, DeployTarget deployTarget) => $"dev deploy: {step} ({deployTarget.Name})";

  internal static string ConfirmPrompt(bool hasDatabase, bool noBrowser)
  {
    string finish = noBrowser ? "print the URL" : "open the app";
    return hasDatabase
      ? $"Deploy (publish, deploy, migrate, smoke, {finish})? [y/N] "
      : $"Deploy (publish, deploy, smoke, {finish}; migrate skipped, no database)? [y/N] ";
  }

  internal static string CompleteMessage(DeployTarget deployTarget, string url) =>
    $"{deployTarget.Name} is up at {url}. Remove it with `dev deprovision --target {deployTarget.Name}`.";

  internal static SmokeFollowUp FollowUpAfterSmoke(DeployTarget deployTarget, string url, bool noBrowser) =>
    new(!noBrowser, CompleteMessage(deployTarget, url));

  internal static string TemporaryForwardStopped(DeployTarget deployTarget) =>
    $"dev deploy: the temporary port-forward for {deployTarget.Name} has stopped. `dev open --target {deployTarget.Name}` keeps one.";

  internal static string SmokeNeedsResourceGroup(DeployTarget deployTarget) =>
    $"dev deploy: smoke needs the resource group to read the {deployTarget.Name} ingress host. "
    + "Set Azure__ResourceGroup or the AppHost user secret Azure:ResourceGroup (the deployment is up). "
    + $"Re-run: dev deploy --target {deployTarget.Name}";

  internal static string? PasskeyHostProblem(string? value, string rpId = "", string origins = "")
  {
    if (rpId.Length != 0 || origins.Length != 0)
    {
      return TimeWarp.Architecture.Aspire.PasskeyDomain.Problem(value?.Trim(), rpId, origins);
    }

    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    string host = value.Trim();
    return TimeWarp.Architecture.Aspire.PasskeyDomain.IsValid(host)
      ? null
      : "Parameters:passkey-rp-host must be a bare DNS host name (no scheme, port, path, or IP). "
        + "It is appended to WebAuthnOptions:AllowedRpIds. localhost is already allowed.";
  }
}
