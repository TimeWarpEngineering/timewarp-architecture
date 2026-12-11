#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion
#region Design
// These usings are global because each type is referenced inside every template-flag combination.
// WithScalar applies only to the api project resource. DotnetProjectResource is the AddDotnetProject
// type. KubernetesEnvironmentResource (Helm) and AzureContainerAppEnvironmentResource (aca) are
// referenced in every combination. AddTimeWarpStateDevTools and WithTimeWarpStateDevTools apply
// because web-server is the inspected app. AddTimeWarpDevTools (the app's DevTools host) sits in the
// same web block, because the host project lives under web/projects. IsDevelopment gates the Postgres WithRepl command.
// Postgres is declared only inside the web block, so that using is nested the same way and stays
// IDE0005-clean in every combination.
#endregion
#if(api)
global using Aspire.Customization.AppHost;
#endif
#if(web)
global using TimeWarp.State.DevTools.Hosting;
global using TimeWarp.DevTools.Hosting;
#if(postgres)
global using Microsoft.Extensions.Hosting;
#endif
#endif
#if(yarp)
global using Aspire.Hosting.Yarp;
global using Aspire.Hosting.Yarp.Transforms;
#endif
global using Aspire.Hosting.Dotnet;
global using Aspire.Hosting.Kubernetes;
global using Aspire.Hosting.Azure.AppContainers;
global using Microsoft.Extensions.Diagnostics.HealthChecks;
global using System.Diagnostics;
global using static TimeWarp.Architecture.Aspire.Constants;
global using Azure.Provisioning.AppContainers;
global using TimeWarp.Foundation.Configuration;
