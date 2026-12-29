#region Purpose
// Aspire AppHost resource names: project resources aliased to ServiceNames for service discovery,
// plus the Postgres container/database resource names (the database name doubles as its ConnectionStrings key)
// and the aca-neon connection-string parameter names.
#endregion
#region Design
// ApiServerProjectResourceName: Aliases of ServiceNames.* — the apps' server-side named HttpClients
// use https+http://{name} through Aspire service discovery, which Aspire keys by these resource
// names. Const-to-const aliasing makes drift impossible; TWA0007 additionally guards any
// hand-written AddDotnetProject name. (Also matches the Docker/K8s YARP config.)
// YarpResourceName: Literal, not an alias: dev-cli reads this file as text. The value must equal
// ServiceNames.IngressServiceName so TWA0007 accepts AddDotnetProject(YarpResourceName, …).
// ApiServerProjectPath: Aspire 17 AddDotnetProject paths, relative to this AppHost's directory.
// They replace the AppHost ProjectReferences and generated Projects.* types AddProject<T> needed.
// DevToolsHostProjectPath goes to the path overload of AddTimeWarpDevTools for the same reason:
// AddTimeWarpDevTools<TProject>() would need a Projects.* type, so a ProjectReference.
// PostgresResourceName: Postgres resource names are intentionally NOT ServiceNames.* values:
// TWA0007 and service discovery govern AddDotnetProject resources only (server-side BaseAddress
// resolution), and Postgres is a container resource, not a project. The database resource name
// doubles as the ConnectionStrings key Aspire injects (ConnectionStrings__postgres-db), which is
// why PostgresDbModule reads the connection string by this same constant. This file is
// compile-linked into web-server (see web-server.csproj), so AppHost and PostgresDbModule reference
// one constant and cannot drift.
// PostgresDataVolumeTarget: data volume mount for the default postgres image (18.x). Aspire's
// WithDataVolume picks /var/lib/postgresql for 18+ (docker-library/postgres#1259 moved the volume
// up a level so pg_upgrade --link works); the image's own PGDATA is /var/lib/postgresql/18/docker,
// INSIDE this mount — so the env var below names the mount, never PGDATA. Pinning an image <= 17
// would need /var/lib/postgresql/data here; aspire-tests compares this against WithDataVolume's
// choice.
// WebMigrationsResourceName: Aspire AddEFMigrations resource name (not an AddDotnetProject —
// TWA0007 N/A; keep const alongside Postgres names so AppHost wiring cannot drift from
// docs/scripts).
// ComposeEnvironmentResourceName: Docker Compose publish environment (also the `aspire do
// prepare-<name>` step name), its fixed data volume name, and the publish-only parameters that land
// in the generated .env.
// IngressPortParameterName: ingress-port has no value in code. appsettings.json commits
// Parameters:ingress-port (the template's ingressPort port generator rewrites it per generated
// app), and dev open forwards / opens that same port on every target.
// PasskeyRpHostParameterName adds an optional public passkey host. Empty means no extra host.
// PasskeyRpIdParameterName selects a permanent RP ID for that site. PasskeyOriginsParameterName
// lists its exact sign-in origins, whose subdomains also need HTTPS bindings on ACA.
// On Azure Container Apps it also binds the subdomain and managed certificate on the public app.
// Both ACA targets reject localhost and root domains.
// PublishTargetConfigurationKey: publish target switch. Aspire assigns each compute resource to
// exactly ONE compute environment, so Compose and Kubernetes cannot both publish one model; `aspire
// publish -- --Publish:Target=kubernetes` selects the Helm chart (default: compose).
// KubernetesEnvironmentResourceName: Kubernetes publish environment (Helm chart), its cluster
// Ingress, container registry, and the publish-only parameters for Helm placement, registry and
// storage. The four value-less ones (namespace, release name, registry endpoint and repository)
// get their values from the Parameters section of appsettings.json under these same names.
// ContainerAppsEnvironmentResourceName: Azure Container Apps publish environment (Bicep). Its
// registry, Log Analytics workspace and the Flexible Server's Key Vault are named by Aspire from
// this and the postgres resource name.
// NeonPooledConnectionStringParameterName: aca-neon Postgres is external Neon. web-server receives
// the pooled parameter as ConnectionStrings__postgres-db. The migration resource references the
// direct parameter under that same connection-string name. dev-cli treats both names as secret
// parameters and does not forward them.
// StateDevToolsEndpointEnvironmentVariable: the origin web-server's State exporter posts to
// (TimeWarpStateDevToolsExport.EndpointEnvironmentVariable); the AppHost sets it to the DevTools
// host's http endpoint. StateDevToolsWebServerCorsOriginsEnvironmentVariable: the State plugin's
// ingest CORS list (DevToolsIngestCors.OriginsEnvironmentVariable), filled from web-server's
// endpoints. StateDevToolsCorsOriginsEnvironmentVariable: the plugin's configuration key
// TimeWarp:State:DevTools:CorsOrigins as an environment variable. The plugin unions the two; this
// one carries the ingress origins. The AppHost references neither State package, so these are
// literals; state-dev-tools-model-tests asserts them by name.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal class Constants
{
  public const string ApiServerProjectResourceName = ServiceNames.ApiServiceName;
  public const string WebServerProjectResourceName = ServiceNames.WebServiceName;
  public const string GrpcServerProjectResourceName = ServiceNames.GrpcServiceName;
  public const string YarpProjectResourceName = ServiceNames.YarpServiceName;
  public const string YarpResourceName = "ingress";

  public const string ApiServerProjectPath = "../../../api/projects/api-server/api-server.csproj";
  public const string GrpcServerProjectPath = "../../../grpc/projects/grpc-server/grpc-server.csproj";
  public const string WebServerProjectPath = "../../../web/projects/web-server/web-server.csproj";
  public const string YarpProjectPath = "../../../yarp/yarp.csproj";
  public const string DevToolsHostProjectPath = "../../../web/projects/dev-tools-host/dev-tools-host.csproj";

  public const string PostgresResourceName = "postgres";
  public const string PostgresDatabaseResourceName = "postgres-db";

  public const string PostgresDataVolumeTarget = "/var/lib/postgresql";
  public const string PostgresDataVolumeEnvironmentVariable = "POSTGRES_DATA_VOLUME";

  public const string WebMigrationsResourceName = "web-migrations";

  public const string ComposeEnvironmentResourceName = "compose";
  public const string PostgresPublishedDataVolumeName = "postgres-data";
  public const string IngressPortParameterName = "ingress-port";
  public const string PasskeyRpIdParameterName = "passkey-rp-id";
  public const string PasskeyOriginsParameterName = "passkey-origins";
  public const string PasskeyRpHostParameterName = "passkey-rp-host";
  public const string ManagedCertificateParameterName = "managed-certificate";
  public const string EntraTenantIdParameterName = "entra-tenant-id";
  public const string EntraClientIdParameterName = "entra-client-id";
  public const string EntraClientSecretParameterName = "entra-client-secret";
  public const string EntraPublicOriginParameterName = "entra-public-origin";

  public const string PublishTargetConfigurationKey = "Publish:Target";
  public const string ComposePublishTarget = "compose";
  public const string KubernetesPublishTarget = "kubernetes";
  public const string ContainerAppsPublishTarget = "aca";
  public const string ContainerAppsNeonPublishTarget = "aca-neon";

  public const string KubernetesEnvironmentResourceName = "k8s";
  public const string KubernetesIngressResourceName = "cluster-ingress";
  public const string ContainerRegistryResourceName = "registry";
  public const string KubernetesNamespaceParameterName = "k8s-namespace";
  public const string HelmReleaseNameParameterName = "helm-release-name";
  public const string HelmChartVersionParameterName = "helm-chart-version";
  public const string IngressClassParameterName = "ingress-class";
  public const string RegistryEndpointParameterName = "registry-endpoint";
  public const string RegistryRepositoryParameterName = "registry-repository";
  public const string PostgresStorageCapacityParameterName = "postgres-storage-capacity";

  public const string ContainerAppsEnvironmentResourceName = "aca-env";

  public const string NeonPooledConnectionStringParameterName = "neon-pooled-connection-string";
  public const string NeonDirectConnectionStringParameterName = "neon-direct-connection-string";
  public const string NeonDirectConnectionResourceName = "neon-direct";

  public const string StateDevToolsEndpointEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  public const string StateDevToolsWebServerCorsOriginsEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS";
  public const string StateDevToolsCorsOriginsEnvironmentVariable = "TimeWarp__State__DevTools__CorsOrigins";
}
