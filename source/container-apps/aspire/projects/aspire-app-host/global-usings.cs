#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion
#region Design
// This file: WithScalar lives here and is only applied to the api project resource.
// This file: Aspire 17: DotnetProjectResource, the AddDotnetProject resource type, in every
// combination.
// This file: KubernetesEnvironmentResource (the Helm publish target) is referenced in every flag
// combination.
// This file: AzureContainerAppEnvironmentResource (the aca publish target), likewise in every
// combination.
// Conditional: AddTimeWarpStateDevTools / WithTimeWarpStateDevTools (web-server is the inspected
// app).
// Conditional: IsDevelopment gates the Postgres WithRepl dashboard command; Postgres is declared
// only inside the web block (program.cs calls PostgresResources there), so the using is nested the
// same way to stay IDE0005-clean in every combination.
#endregion

#if(api)
global using Aspire.Customization.AppHost;
#endif
#if(web)
global using TimeWarp.State.DevTools.Hosting;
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
