#region Purpose
// Server plumbing shared by every container app so hosts compose it instead of duplicating it.
#endregion

#region Design
// Implements IAspNetModule's static hooks so each server's Program composes modules uniformly.
// ConfigureConfiguration is a no-op host hook: configuration-source composition (Azure App
// Config, Key Vault, custom providers) belongs in the host's Program, not this published
// foundation package — libraries must not Console.Write credentials or force Azure package
// weight on every consumer. ConfigureEndpoints is a no-op host hook too: the
// module maps no endpoints, in any environment, because a configuration dump over HTTP would
// expose every environment variable and secret the process holds. The
// FluentValidation DisplayNameResolver emits "Type:Member" so validation errors disambiguate
// identically named properties across contracts.
// ConfigureServices Applies ContractSerializationDefaults to HttpJsonOptions so the host
// wire shape matches the SPA/CLI/tests seam (camelCase properties; PascalCase string enums).
// Mvc.JsonOptions was removed with MVC BaseEndpoint — no MVC consumers.
// OpenAPI: FastEndpoints.OpenApi's OpenApiDocument (not raw services.AddOpenApi) so FE
// transformers and endpoint metadata flow into the document. OpenAPI/Scalar feature tags
// come from generator Description.WithTags (namespace leaf under Features, plus additive
// [OpenApiTags]); FE Tags is filter-only and does not set OpenAPI operation tags.
// AutoTagPathSegmentIndex=0 disables route-segment auto-tags so they do not compete with
// those explicit OpenAPI tags. EnableJWTBearerAuth stays off and FastEndpoints AddAuth is not
// called: FastEndpoints' document pass writes every registered scheme onto an endpoint with no
// AuthSchemes, after the operation transformers ran. OpenApiOperationSecurity adds
// JWTBearerAuth when the host passes OpenApiAgentBearer and IdentitySessionCookie (apiKey in a
// cookie) when it passes OpenApiSessionCookie, and writes every operation's security from its
// AuthSchemeNames: bearer with the host's scopes, the session, both as alternatives, or [] for
// an anonymous verb. UseScalarApiReference must run after UseFastEndpoints;
// MapOpenApi serves /openapi/{doc}.json and MapScalarApiReference points at that
// DocumentName via AddDocument, with JWTBearerAuth as the preferred scheme so Authorize
// applies the bearer. OpenApiOneOf publishes the OneOf response union as its wire shape
// (success body at 200, SharedProblemDetails as problem+json). OpenApiProblemDetails completes
// that one problem component (errors, extension members), documents 400 on operations with a
// validator, and after the host callback checks that every problem+json response references it.
// OpenApiTypedId publishes every [TypedId] struct as string uuid, the Guid string its converter
// writes, and Nullable<T> of one as [null, string] uuid. A Description attribute on the struct
// is copied onto that schema after the converter's shape is replaced. OpenApiDescription copies
// a Description attribute the generator left blank: the type onto its component, a property onto
// an inline schema, or onto x-ref-description when the property is a $ref. No .xml documentation
// file sits beside an assembly (Directory.Build.props), so FastEndpoints' XML lookup finds
// nothing. Microsoft.AspNetCore.OpenApi also writes those attributes during schema generation;
// the transformer fills a schema it left blank. OpenApiExample copies an [Example] onto the
// property's schema.
// OpenApiValidatorRequired publishes
// required from each request's validators (unconditional NotEmpty/NotNull) on the body schema
// and query parameters, and its document check, registered last, fails a request member that
// lost required.
// OpenApiPublicServer replaces
// the document's servers with the forwarded public origin, writes every server URL without a
// trailing slash, and Scalar's Servers list stays empty and follows that document.
// documentInfo (host-supplied) sets info.contact and info.license from the host assembly's
// repository metadata and names the root tag descriptions. OpenApiRootTags runs after the host
// callback and declares every operation tag at the root; its check, registered last, fails an
// undeclared tag, and an undescribed one when the host passed descriptions.
// documentPublicWebRoutes (web-server only) adds GET /api/health and the /api tip alias,
// and records /.well-known discovery documents and liveness in info.description plus
// x-timewarp-excluded-routes; excludedWebRoutes appends the host's own non-operation routes.
// ExcludeNonFastEndpoints stays on. Api-server does not opt in.
// OpenApiOperationNames writes each operationId and summary from the contract's [Operation]
// (the generated OperationName and OperationDescription constants), fills parameter and
// interface-declared property descriptions from [Description], and its check, registered last,
// fails a repeated operationId and a backtick-quoted operation id in a description that no
// operation has.
// configureOpenApi runs after those transformers so a host can add product responses
// (payment 402/503) without putting product routes in this assembly.
// ConfigureServices: Contract-seam serialization (camelCase properties + PascalCase string enums).
// Without this, the server would emit default STJ integers while the SPA/CLI/tests use
// ContractSerializationDefaults.
// AddOpenApi: Registers a FastEndpoints OpenAPI document for Scalar (and any other document
// consumers). serviceCollection is the host service collection. apiVersion is the document name
// and version (for example "v1") and must match AddDocument. apiTitle is the title shown in Scalar.
// agentBearer is the scheme name and policy-to-scope map; null means the document does not
// advertise agent bearer auth. documentPublicWebRoutes, when true, lists GET /api/health and the
// GET|POST /api tip alias, and records the /.well-known/* discovery documents and liveness as
// excluded routes. Api-server leaves this false: those routes are not on that host.
// configureOpenApi is the host callback after the shared transformers; null adds none.
// sessionCookie is the browser session scheme and cookie name; null means the document does not
// advertise the session cookie. excludedWebRoutes are host routes that are served but are not
// operations, and they are listed only when documentPublicWebRoutes is true. documentInfo is
// contact, license, and root tag descriptions; null leaves root tags without descriptions and
// info without contact or license.
// AddOpenApi: FastEndpoints.OpenApi — not services.AddOpenApi — so FE transformers and
// Description.WithTags metadata wire up.
// AddOpenApi: Generator emits OpenAPI tags via Description.WithTags (…Features.<Id> leaf /
// [OpenApiTags]). Disable route-segment auto-tags so they do not compete with those explicit tags.
// AddOpenApi: No FastEndpoints auth schemes: its document pass would put every registered scheme on
// an endpoint with no AuthSchemes. OpenApiOperationSecurity adds the schemes instead.
// AddOpenApi: After FastEndpoints' operation transformer, which is registered before this callback.
// Before OpenApiOneOf: each schema transformer walks the tree on its own, parent first, and OneOf's
// drops the union's members, so a schema transformer registered after it never reaches the
// SharedProblemDetails arm or any type inside a response.
// AddOpenApi: After OpenApiDeleteRequestBody: the DELETE query parameters it adds can be required.
// AddOpenApi: After OpenApiOneOf: the binary 2xx content replaces the success arm OneOf split out.
// AddOpenApi: After the host callback: operations a host transformer adds are counted.
// AddOpenApi: Last: every transformer that writes a problem response, rewrites a request, or tags
// an operation has run.
// AddOpenApi: The server transformer reads the request through IHttpContextAccessor. Hosts that
// already register it are unchanged (TryAdd).
#endregion

namespace TimeWarp.Foundation;

public class CommonServerModule : IAspNetModule
{
  public static void ConfigureConfiguration(ConfigurationManager configurationManager) { }

  public static void ConfigureEndpoints(WebApplication webApplication) { }

  public static void ConfigureMiddleware(WebApplication webApplication) { }
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ValidatorOptions.Global.DisplayNameResolver =
      (type, memberInfo, lambdaExpression) =>
      {
        _ = lambdaExpression;
        return type != null && memberInfo != null ? $"{type.Name}:{memberInfo.Name}" : null;
      };

    serviceCollection.ConfigureHttpJsonOptions(
      jsonOptions => ContractSerializationDefaults.Apply(jsonOptions.SerializerOptions));
  }

  public static void AddOpenApi
  (
    IServiceCollection serviceCollection,
    string apiVersion,
    string apiTitle
  )
  {
    AddOpenApi(serviceCollection, apiVersion, apiTitle, null);
  }

  public static void AddOpenApi
  (
    IServiceCollection serviceCollection,
    string apiVersion,
    string apiTitle,
    OpenApiAgentBearer? openApiAgentBearer,
    bool documentPublicWebRoutes = false,
    Action<OpenApiOptions>? configureOpenApi = null,
    OpenApiSessionCookie? openApiSessionCookie = null,
    IReadOnlyList<OpenApiExcludedRoute>? excludedWebRoutes = null,
    OpenApiDocumentInfo? openApiDocumentInfo = null
  )
  {
    if (openApiAgentBearer is not null)
    {
      serviceCollection.AddSingleton(openApiAgentBearer);
    }

    serviceCollection.OpenApiDocument
    (
      documentOptions =>
      {
        documentOptions.DocumentName = apiVersion;
        documentOptions.Title = apiTitle;
        documentOptions.Version = apiVersion;
        documentOptions.AutoTagPathSegmentIndex = 0;
        documentOptions.ExcludeNonFastEndpoints = true;
        documentOptions.EnableJWTBearerAuth = false;

        documentOptions.ConfigureOpenApi = openApiOptions =>
        {
          OpenApiProblemDetails.Register(openApiOptions);
          OpenApiTypedId.Register(openApiOptions);
          OpenApiDescription.Register(openApiOptions);
          OpenApiExample.Register(openApiOptions);
          OpenApiOperationNames.RegisterSchemaDescriptions(openApiOptions);
          OpenApiOneOf.Register(openApiOptions);
          OpenApiDeleteRequestBody.Register(openApiOptions);
          OpenApiValidatorRequired.Register(openApiOptions);
          OpenApiOperationNames.Register(openApiOptions);
          OpenApiBinaryContent.Register(openApiOptions);
          OpenApiOperationSecurity.Register(openApiOptions, openApiAgentBearer, openApiSessionCookie);

          OpenApiPublicServer.Register(openApiOptions);
          if (documentPublicWebRoutes)
          {
            OpenApiDiscoveryCoverage.Register(openApiOptions, excludedWebRoutes);
          }

          openApiDocumentInfo?.Register(openApiOptions);

          configureOpenApi?.Invoke(openApiOptions);
          OpenApiRootTags.Register(openApiOptions, openApiDocumentInfo?.TagDescriptions);
          OpenApiProblemDetails.RegisterDocumentCheck(openApiOptions);
          OpenApiValidatorRequired.RegisterDocumentCheck(openApiOptions);
          OpenApiRootTags.RegisterDocumentCheck(openApiOptions, openApiDocumentInfo?.TagDescriptions);
          OpenApiOperationNames.RegisterDocumentCheck(openApiOptions);
        };
      }
    );
    serviceCollection.AddHttpContextAccessor();
  }

  public static void UseScalarApiReference
  (
    WebApplication webApplication,
    string apiVersion,
    string apiTitle
  )
  {
    webApplication.MapOpenApi();
    webApplication.MapScalarApiReference
    (
      scalarOptions =>
      {
        scalarOptions
          .WithTitle(apiTitle)
          .AddDocument(apiVersion, apiTitle)
          .SortTagsAlphabetically()
          .ExpandAllTags();
        if (webApplication.Services.GetService<OpenApiAgentBearer>() is not null)
        {
          scalarOptions.AddPreferredSecuritySchemes([OpenApiBearerSecurity.SchemeName]);
        }
      }
    );
  }
}
