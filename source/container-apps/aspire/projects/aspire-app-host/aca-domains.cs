#region Purpose
// Bind each distinct sign-in host to the certificate dev deploy prepares for that name.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class AcaDomains
{
  internal static Action<ContainerApp> Bind(IResourceBuilder<ParameterResource>? hostParameterResourceBuilder)
  {
    if (hostParameterResourceBuilder is null) return _ => { };

    IDistributedApplicationBuilder distributedApplicationBuilder = hostParameterResourceBuilder.ApplicationBuilder;
    string host = AcaHost.Parse(PublishParameter.Read(distributedApplicationBuilder, PasskeyRpHostParameterName))!;
    string origins = PublishParameter.Read(distributedApplicationBuilder, PasskeyOriginsParameterName);
    string[] hosts = AcaHost.CustomHosts(host, origins);
    List<Action<ContainerApp>> bindings = [];
    for (int index = 0; index < hosts.Length; index++)
    {
      string suffix = index == 0 ? "" : $"-{index}";
      IResourceBuilder<ParameterResource> domainParameterResourceBuilder = index == 0 ? hostParameterResourceBuilder
        : distributedApplicationBuilder.AddParameter(PasskeyRpHostParameterName + suffix, hosts[index], publishValueAsDefault: true);
      IResourceBuilder<ParameterResource> certificateParameterResourceBuilder = distributedApplicationBuilder.AddParameter(
        ManagedCertificateParameterName + suffix, AcaHost.CertificateName(hosts[index]), publishValueAsDefault: true);
      bindings.Add(containerApp => containerApp.ConfigureCustomDomain(domainParameterResourceBuilder, certificateParameterResourceBuilder));
    }

    return containerApp => bindings.ForEach(bind => bind(containerApp));
  }
}
