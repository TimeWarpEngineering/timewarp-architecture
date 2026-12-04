#region Purpose
// Gates `dev deploy` / `dev deprovision` target parsing: default target, case-insensitive resolution, the unknown-target refusal,
// and which targets need the yarp ingress.
#endregion

namespace AspireDeploy_;

internal class Targets_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Targets_Given_>();

  public static Task NoTarget_Should_UseTheAppHostDefaultCompose()
  {
    AspireDeploy.ResolveTarget(null).ShouldBe(AspireDeploy.ComposeDeployTarget);
    AspireDeploy.ResolveTarget(" ").ShouldBe(AspireDeploy.ComposeDeployTarget);
    return Task.CompletedTask;
  }

  public static Task KnownTargets_Should_ResolveCaseInsensitively()
  {
    AspireDeploy.ResolveTarget("compose").ShouldBe(AspireDeploy.ComposeDeployTarget);
    AspireDeploy.ResolveTarget("Kubernetes").ShouldBe(AspireDeploy.KubernetesDeployTarget);
    AspireDeploy.ResolveTarget("ACA").ShouldBe(AspireDeploy.ContainerAppsDeployTarget);
    AspireDeploy.ResolveTarget("aca-neon").ShouldBe(AspireDeploy.ContainerAppsNeonDeployTarget);
    AspireDeploy.ResolveTarget("ACA-NEON").ShouldBe(AspireDeploy.ContainerAppsNeonDeployTarget);
    return Task.CompletedTask;
  }

  public static Task UnknownTarget_Should_BeRefusedWithTheValidList()
  {
    AspireDeploy.ResolveTarget("swarm").ShouldBeNull();
    string message = AspireDeploy.UnknownTargetMessage("swarm");
    message.ShouldContain("'swarm'");
    message.ShouldContain("compose, kubernetes, aca, aca-neon");
    return Task.CompletedTask;
  }

  public static Task OnlyComposeAndKubernetes_Should_ServeThroughTheIngress()
  {
    AspireDeploy.ServesThroughIngress(null).ShouldBeTrue();
    AspireDeploy.ServesThroughIngress("compose").ShouldBeTrue();
    AspireDeploy.ServesThroughIngress("kubernetes").ShouldBeTrue();
    AspireDeploy.ServesThroughIngress("aca").ShouldBeFalse();
    AspireDeploy.ServesThroughIngress("ACA-NEON").ShouldBeFalse();
    AspireDeploy.ServesThroughIngress("swarm").ShouldBeFalse();
    return Task.CompletedTask;
  }
}
