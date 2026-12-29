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
    int alias = 0;
    foreach (string domain in hosts)
    {
      bool primary = domain.Equals(host, StringComparison.OrdinalIgnoreCase);
      string suffix = primary ? "" : $"-{++alias}";
      string domainParameterName = PasskeyRpHostParameterName + suffix;
      string certificateParameterName = ManagedCertificateParameterName + suffix;
      IResourceBuilder<ParameterResource> domainParameterResourceBuilder = primary ? hostParameterResourceBuilder
        : distributedApplicationBuilder.AddParameter(domainParameterName, domain, publishValueAsDefault: true);
      IResourceBuilder<ParameterResource> certificateParameterResourceBuilder = distributedApplicationBuilder.AddParameter(certificateParameterName, AcaHost.CertificateName(domain), publishValueAsDefault: true);
      bindings.Add(containerApp => containerApp.ConfigureCustomDomain(domainParameterResourceBuilder, certificateParameterResourceBuilder));
    }

    return containerApp => bindings.ForEach(bind => bind(containerApp));
  }
}
