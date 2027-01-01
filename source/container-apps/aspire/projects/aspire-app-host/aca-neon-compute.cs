#region Purpose
// Scale and size applied only to the aca-neon publish target's container apps.
#endregion

#region Design
// Neon Free suspends compute after 5 minutes and that cannot be turned off, and the
// ACA consumption grant is spent by replicas that stay up. minReplicas 0 lets the app scale to
// zero; maxReplicas 1 and the consumption minimum (0.25 CPU, 0.5Gi) keep a cold start small.
// The callback runs after Aspire has built the container app, so it only overwrites scale and
// each container's CPU and memory. It publishes no HTTP probe. Aspire does not emit one for
// Compose, Kubernetes, or ACA, so nothing polls /alive. A probe that opened Postgres would keep
// Neon awake.
// A worker in this process must not poll Postgres every five minutes or less. Neon suspends five
// minutes after the last query, and that poll starts the window over. The cross-replica discovery
// read is every 15 minutes, so a quiet queue still suspends. HTTP scale does not see the
// loop. cooldownPeriod defaults to 300 seconds and replica limits are per revision
// (https://learn.microsoft.com/en-us/azure/container-apps/scale-app), so a running job does not
// hold the replica. MinReplicas, MaxReplicas, CpuCores, and Memory stay at the values below.
// The worker rules are skills/tw-background-jobs.
// CPU is stored as a double. Azure.Provisioning.BicepSyntax.Value formats it with the invariant
// culture when it writes Bicep (json('0.25')), so the process culture does not change the literal.
// ApplyTo: Applies to each declared project when the target is aca-neon. The ingress applies it to
// itself (IngressResource), because only the publish-mode image is a container app.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class AcaNeonCompute
{
  internal const int MinReplicas = 0;
  internal const int MaxReplicas = 1;
  internal const double CpuCores = 0.25;
  internal const string Memory = "0.5Gi";

  internal const string RetryCount = "6";

  internal const string RetryDelaySeconds = "8";

  internal static void Apply(ContainerApp containerApp)
  {
    containerApp.Template.Scale.MinReplicas = MinReplicas;
    containerApp.Template.Scale.MaxReplicas = MaxReplicas;

    foreach (Azure.Provisioning.BicepValue<ContainerAppContainer> containerBicepValue in containerApp.Template.Containers)
    {
      if (containerBicepValue.Value is not ContainerAppContainer containerAppContainer)
      {
        continue;
      }

      containerAppContainer.Resources.Cpu = CpuCores;
      containerAppContainer.Resources.Memory = Memory;
    }
  }

  internal static void ApplyTo(PublishTarget publishTarget, AppHostProjects appHostProjects)
  {
    if (!publishTarget.IsContainerAppsNeon)
    {
      return;
    }

#if api
    appHostProjects.ApiServerResourceBuilder.PublishAsAzureContainerApp((_, containerApp) => Apply(containerApp));
#endif
#if grpc
    appHostProjects.GrpcServerResourceBuilder.PublishAsAzureContainerApp((_, containerApp) => Apply(containerApp));
#endif
#if web
    appHostProjects.WebServerResourceBuilder.PublishAsAzureContainerApp((_, containerApp) => Apply(containerApp));
#endif
  }
}
