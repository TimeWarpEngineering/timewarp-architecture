#region Purpose
// Locks the one-command deploy order by running DeployPipeline.RunAsync with fake steps,
// and the stop-on-failure text, without Aspire.
#endregion

namespace DeployPipeline_;

internal class Steps_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Steps_Given_>();

  public static Task Database_Should_PublishDeployMigrateThenSmoke()
  {
    DeployPipeline.Steps(hasDatabase: true).ShouldBe(["publish", "deploy", "migrate", "smoke"]);
    return Task.CompletedTask;
  }

  public static Task NoDatabase_Should_SkipMigrate()
  {
    DeployPipeline.Steps(hasDatabase: false).ShouldBe(["publish", "deploy", "smoke"]);
    string message = DeployPipeline.SkipMigrateMessage(AspireDeploy.ComposeDeployTarget);
    message.ShouldContain("compose");
    message.ShouldContain("no database");
    message.ShouldContain("migrate is skipped");
    return Task.CompletedTask;
  }
}

internal class Stop_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Stop_Given_>();

  public static Task PublishFailure_Should_NamePublishAndNothingElse()
  {
    string message = DeployPipeline.FailureMessage(DeployPipeline.Publish, AspireDeploy.ContainerAppsNeonDeployTarget, 2);
    message.ShouldContain("exit 2");
    message.ShouldContain("Nothing else ran");
    message.ShouldContain("dev publish aca-neon");
    message.ShouldNotContain("dev deploy migrate");
    message.ShouldNotContain("dev deploy --target");
    return Task.CompletedTask;
  }

  public static Task DeployFailure_Should_NameDeployAfterPublishFinished()
  {
    string message = DeployPipeline.FailureMessage(DeployPipeline.Deploy, AspireDeploy.ContainerAppsNeonDeployTarget, 3);
    message.ShouldContain("exit 3");
    message.ShouldContain("Publish already finished");
    message.ShouldContain("dev deploy --target aca-neon");
    message.ShouldNotContain("dev deploy migrate");
    return Task.CompletedTask;
  }

  public static Task MigrateFailure_Should_NameMigrateOnly()
  {
    string message = DeployPipeline.FailureMessage(DeployPipeline.Migrate, AspireDeploy.KubernetesDeployTarget, 4);
    message.ShouldContain("exit 4");
    message.ShouldContain("Publish and deploy already finished");
    message.ShouldContain("dev deploy migrate --target kubernetes");
    return Task.CompletedTask;
  }

  public static Task SmokeFailure_Should_NameOnlyAttemptedPaths()
  {
    string beforeRequest = DeployPipeline.FailureMessage(DeployPipeline.Smoke, AspireDeploy.ContainerAppsDeployTarget, 1, []);
    beforeRequest.ShouldNotContain("/");
    string firstProbe = DeployPipeline.FailureMessage(DeployPipeline.Smoke, AspireDeploy.ComposeDeployTarget, 1, ["/web-server/alive"]);
    firstProbe.ShouldContain("/web-server/alive");
    firstProbe.ShouldNotContain("/api/identity/sign-in-methods");
    return Task.CompletedTask;
  }

  public static Task SmokeFailure_Should_SayTheDeploymentIsUp()
  {
    string message = DeployPipeline.FailureMessage(
      DeployPipeline.Smoke, AspireDeploy.ContainerAppsDeployTarget, 1, DeployPipeline.SmokePathsFor("web-server"));
    message.ShouldContain("Re-check /alive");
    message.ShouldContain("The deployment is up");
    message.ShouldNotContain("/web-server/alive");
    message.ShouldContain("/api/identity/sign-in-methods");
    message.ShouldNotContain("/api/health");
    message.ShouldContain("dev deploy --target aca");
    return Task.CompletedTask;
  }
}

internal class Run_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Run_Given_>();

  public static async Task Database_Should_RunEveryStepInOrder()
  {
    List<string> ran = [];
    int exit = await DeployPipeline.RunAsync(true, (step, _) =>
    {
      ran.Add(step);
      return Task.FromResult(0);
    }, CancellationToken.None);

    exit.ShouldBe(0);
    ran.ShouldBe(["publish", "deploy", "migrate", "smoke"]);
    DeployPipeline.Steps(true).ShouldBe(ran);
  }

  public static async Task NoDatabase_Should_SkipMigrate()
  {
    List<string> ran = [];
    int exit = await DeployPipeline.RunAsync(false, (step, _) =>
    {
      ran.Add(step);
      return Task.FromResult(0);
    }, CancellationToken.None);

    exit.ShouldBe(0);
    ran.ShouldBe(["publish", "deploy", "smoke"]);
    DeployPipeline.Steps(false).ShouldBe(ran);
  }

  public static async Task FirstFailure_Should_StopAndSkipTheRest()
  {
    List<string> ran = [];
    int exit = await DeployPipeline.RunAsync(true, (step, _) =>
    {
      ran.Add(step);
      int code = step == DeployPipeline.Deploy ? 3 : step == DeployPipeline.Publish ? 0 : 9;
      return Task.FromResult(code);
    }, CancellationToken.None);

    exit.ShouldBe(3);
    ran.ShouldBe(["publish", "deploy"]);
  }
}

internal class Smoke_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Smoke_Given_>();

  public static Task Paths_Should_BeTheAnonymousChecksAndNotHealth()
  {
    DeployPipeline.SmokePaths.ShouldBe(["/web-server/alive", "/api/identity/sign-in-methods"]);
    string.Join(' ', DeployPipeline.SmokePaths).ShouldNotContain("/api/health");
    return Task.CompletedTask;
  }

  public static Task WebServerPublicApp_Should_SmokeItsOwnAlivePath()
  {
    DeployPipeline.SmokePathsFor("web-server").ShouldBe(["/alive", "/api/identity/sign-in-methods"]);
    DeployPipeline.SmokePathsFor("ingress").ShouldBe(DeployPipeline.SmokePaths);
    string.Join(' ', DeployPipeline.WebServerSmokePaths).ShouldNotContain("/api/health");
    return Task.CompletedTask;
  }

  public static Task Retry_Should_CoverAColdStartAndNotAClientError()
  {
    DeployPipeline.ShouldRetrySmoke(null).ShouldBeTrue();
    DeployPipeline.ShouldRetrySmoke(500).ShouldBeTrue();
    DeployPipeline.ShouldRetrySmoke(503).ShouldBeTrue();
    DeployPipeline.ShouldRetrySmoke(404).ShouldBeFalse();
    DeployPipeline.ShouldRetrySmoke(200).ShouldBeFalse();
    DeployPipeline.SmokeUrl("https://app.example/", "/web-server/alive").ShouldBe("https://app.example/web-server/alive");
    return Task.CompletedTask;
  }
}

internal class PasskeyHost_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PasskeyHost_Given_>();

  public static Task EmptyOrDns_Should_BeAccepted()
  {
    DeployPipeline.PasskeyHostProblem(null).ShouldBeNull();
    DeployPipeline.PasskeyHostProblem("  ").ShouldBeNull();
    DeployPipeline.PasskeyHostProblem("localhost").ShouldBeNull();
    DeployPipeline.PasskeyHostProblem("app.example").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Permanent_Rp_Id_Should_Require_Coverage()
  {
    DeployPipeline.PasskeyHostProblem("app.example.com", "example.com").ShouldBeNull();
    DeployPipeline.PasskeyHostProblem("app.example.com", "com").ShouldNotBeNull();
    DeployPipeline.PasskeyHostProblem("app.github.io", "github.io").ShouldNotBeNull();
    const string ingress = "ingress.happy.eastus.azurecontainerapps.io";
    DeployPipeline.PasskeyHostProblem(ingress, ingress).ShouldBeNull();
    DeployPipeline.PasskeyHostProblem(ingress, "eastus.azurecontainerapps.io").ShouldNotBeNull();
    DeployPipeline.PasskeyHostProblem("app.eastus.cloudapp.azure.com", "eastus.cloudapp.azure.com").ShouldNotBeNull();
    DeployPipeline.PasskeyHostProblem("new.test", "old.test").ShouldNotBeNull();
    DeployPipeline.PasskeyHostProblem("new.test", "old.test", "https://old.test,https://new.test").ShouldBeNull();
    DeployPipeline.PasskeyHostProblem("new.test", "old.test", "https://old.test,https://new.test/path").ShouldNotBeNull();
    return Task.CompletedTask;
  }

  public static Task SchemePortOrIp_Should_BeRefusedWithoutEchoingTheValue()
  {
    string? scheme = DeployPipeline.PasskeyHostProblem("https://app.example");
    scheme.ShouldNotBeNull();
    scheme.ShouldContain("bare DNS");
    scheme.ShouldNotContain("https://app.example");

    string? address = DeployPipeline.PasskeyHostProblem("10.0.0.1");
    address.ShouldNotBeNull();
    address.ShouldNotContain("10.0.0.1");

    DeployPipeline.PasskeyHostProblem("app.example:443").ShouldNotBeNull();
    return Task.CompletedTask;
  }
}

internal class FollowUp_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FollowUp_Given_>();

  public static Task ReachableIngress_Should_OpenAfterSmoke()
  {
    SmokeFollowUp composeSmokeFollowUp = DeployPipeline.FollowUpAfterSmoke(
      AspireDeploy.ComposeDeployTarget, "http://localhost:36371", noBrowser: false);
    composeSmokeFollowUp.OpenBrowser.ShouldBeTrue();
    composeSmokeFollowUp.Summary.ShouldContain("http://localhost:36371");

    SmokeFollowUp externalSmokeFollowUp = DeployPipeline.FollowUpAfterSmoke(
      AspireDeploy.KubernetesDeployTarget, "http://203.0.113.10", noBrowser: false);
    externalSmokeFollowUp.OpenBrowser.ShouldBeTrue();
    externalSmokeFollowUp.Summary.ShouldContain("http://203.0.113.10");

    SmokeFollowUp containerAppsSmokeFollowUp = DeployPipeline.FollowUpAfterSmoke(
      AspireDeploy.ContainerAppsDeployTarget, "https://ingress.example", noBrowser: false);
    containerAppsSmokeFollowUp.OpenBrowser.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task NoBrowser_Should_PrintTheUrlAndNotOpen()
  {
    SmokeFollowUp smokeFollowUp = DeployPipeline.FollowUpAfterSmoke(
      AspireDeploy.ContainerAppsNeonDeployTarget, "https://ingress.example", noBrowser: true);
    smokeFollowUp.OpenBrowser.ShouldBeFalse();
    smokeFollowUp.Summary.ShouldContain("https://ingress.example");

    string prompt = DeployPipeline.ConfirmPrompt(hasDatabase: true, noBrowser: true);
    prompt.ShouldContain("print the URL");
    prompt.ShouldNotContain("open the app");
    DeployPipeline.ConfirmPrompt(hasDatabase: false, noBrowser: false).ShouldContain("open the app");
    return Task.CompletedTask;
  }

  public static Task KubernetesWithoutAnExternalAddress_Should_HintDevOpenAndNotOpen()
  {
    string stopped = DeployPipeline.TemporaryForwardStopped(AspireDeploy.KubernetesDeployTarget);
    stopped.ShouldContain("dev open --target kubernetes");
    stopped.ShouldContain("temporary port-forward");
    return Task.CompletedTask;
  }
}
