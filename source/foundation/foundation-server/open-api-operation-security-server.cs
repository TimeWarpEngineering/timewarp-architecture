#region Purpose
// Writes each OpenAPI operation's security from the endpoint's authentication schemes: session cookie, agent bearer, both, or none.
#endregion

#region Design
// One operation transformer owns operation.Security so the requirement list cannot drift from
// EndpointDefinition.AuthSchemeNames, the list ASP.NET authorizes with.
// An anonymous verb (AllowAnonymous) gets security: [] so a reader sees it is public on
//   purpose. Microsoft.OpenApi writes an empty list for OpenAPI 3.x.
// The agent scheme listed → JWTBearerAuth with the scopes OpenApiBearerSecurity derives, plus
//   its 401/403 problem responses.
// The session scheme listed, or no scheme listed when the session is the host's
//   DefaultScheme → IdentitySessionCookie with no scopes.
// Both → two requirement objects, bearer first. OpenAPI reads them as alternatives.
// A scheme this host did not describe (for example mock-identity-session alone, or Entra) is
//   left without security; the document test fails when such an operation documents 401.
// The operation description gets one sentence naming what is accepted.
// The schemes are added to components by a document transformer here, not FastEndpoints
// AddAuth: FastEndpoints' document pass runs after operation transformers and writes every
// AddAuth scheme onto an endpoint whose AuthSchemeNames is null, which would replace the
// session-only requirement with bearer-or-session.
// The session scheme is apiKey in a cookie. Its description says the cookie comes only from the
// browser passkey or Entra ceremony, so an agent does not try to obtain it.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiOperationSecurity
{
  internal const string SessionSchemeName = "IdentitySessionCookie";

  internal static OpenApiSecurityScheme CreateSessionScheme(OpenApiSessionCookie openApiSessionCookie)
  {
    ArgumentNullException.ThrowIfNull(openApiSessionCookie);
    return new OpenApiSecurityScheme
    {
      Type = SecuritySchemeType.ApiKey,
      In = ParameterLocation.Cookie,
      Name = openApiSessionCookie.CookieName,
      Description =
        "Browser session cookie. It is issued only by the browser sign-in ceremony (passkey or Entra) "
        + "and is HttpOnly, so an agent or a generated client cannot obtain it. "
        + "Operations that also accept an agent token list JWTBearerAuth as an alternative requirement. "
        + "A missing or expired session answers 401 with an empty body and no WWW-Authenticate header."
    };
  }

  internal static void Register
  (
    OpenApiOptions openApiOptions,
    OpenApiAgentBearer? openApiAgentBearer,
    OpenApiSessionCookie? openApiSessionCookie
  )
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer((openApiDocument, openApiDocumentTransformerContext, cancellationToken) =>
    {
      _ = openApiDocumentTransformerContext;
      _ = cancellationToken;
      AddSchemes(openApiDocument, openApiAgentBearer, openApiSessionCookie);
      return Task.CompletedTask;
    });
    openApiOptions.AddOperationTransformer((openApiOperation, openApiOperationTransformerContext, cancellationToken) =>
      TransformAsync(openApiOperation, openApiOperationTransformerContext, openApiAgentBearer, openApiSessionCookie, cancellationToken));
  }

  private static void AddSchemes(OpenApiDocument openApiDocument, OpenApiAgentBearer? openApiAgentBearer, OpenApiSessionCookie? openApiSessionCookie)
  {
    if (openApiAgentBearer is null && openApiSessionCookie is null)
    {
      return;
    }

    openApiDocument.Components ??= new OpenApiComponents();
    openApiDocument.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    if (openApiAgentBearer is not null)
    {
      openApiDocument.Components.SecuritySchemes[OpenApiBearerSecurity.SchemeName] =
        OpenApiBearerSecurity.CreateScheme(openApiAgentBearer.PolicyScopes.Values.ToList());
    }

    if (openApiSessionCookie is not null)
    {
      openApiDocument.Components.SecuritySchemes[SessionSchemeName] = CreateSessionScheme(openApiSessionCookie);
    }
  }

  private static async Task TransformAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    OpenApiAgentBearer? openApiAgentBearer,
    OpenApiSessionCookie? openApiSessionCookie,
    CancellationToken cancellationToken
  )
  {
    EndpointDefinition? endpointDefinition = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .SingleOrDefault();
    if (endpointDefinition is null || openApiOperationTransformerContext.Document is null)
    {
      return;
    }

    if (IsAnonymous(endpointDefinition, openApiOperationTransformerContext.Description.HttpMethod))
    {
      openApiOperation.Security = [];
      return;
    }

    bool acceptsAgent = openApiAgentBearer is not null && Lists(endpointDefinition, openApiAgentBearer.SchemeName);
    bool acceptsSession = openApiSessionCookie is not null
      && (Lists(endpointDefinition, openApiSessionCookie.SchemeName) || (openApiSessionCookie.IsDefaultScheme && ListsNone(endpointDefinition)));
    if (!acceptsAgent && !acceptsSession)
    {
      return;
    }

    List<OpenApiSecurityRequirement> requirements = [];
    List<string> scopes = [];
    if (acceptsAgent)
    {
      scopes = OpenApiBearerSecurity.ScopesFor(endpointDefinition, openApiAgentBearer!);
      requirements.Add(new OpenApiSecurityRequirement
      {
        [new OpenApiSecuritySchemeReference(OpenApiBearerSecurity.SchemeName, openApiOperationTransformerContext.Document, null)] = scopes
      });
    }

    if (acceptsSession)
    {
      requirements.Add(new OpenApiSecurityRequirement
      {
        [new OpenApiSecuritySchemeReference(SessionSchemeName, openApiOperationTransformerContext.Document, null)] = []
      });
    }

    openApiOperation.Security = requirements;
    openApiOperation.Description = OpenApiBearerSecurity.AppendNote
    (
      openApiOperation.Description,
      Note(acceptsAgent, acceptsSession, openApiAgentBearer is not null, scopes)
    );
    if (acceptsAgent)
    {
      IOpenApiSchema problemOpenApiSchema = await OpenApiProblemDetails.ReferenceAsync(openApiOperationTransformerContext, cancellationToken).ConfigureAwait(false);
      OpenApiBearerSecurity.DocumentBearerFailures(openApiOperation, endpointDefinition, problemOpenApiSchema);
    }
  }

  private static bool IsAnonymous(EndpointDefinition endpointDefinition, string? httpMethod)
  {
    if (endpointDefinition.AnonymousVerbs is null || string.IsNullOrEmpty(httpMethod))
    {
      return false;
    }

    foreach (string verb in endpointDefinition.AnonymousVerbs)
    {
      if (string.Equals(verb, httpMethod, StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }

  private static bool Lists(EndpointDefinition endpointDefinition, string schemeName) =>
    endpointDefinition.AuthSchemeNames?.Contains(schemeName, StringComparer.Ordinal) == true;

  private static bool ListsNone(EndpointDefinition endpointDefinition) =>
    endpointDefinition.AuthSchemeNames is null || endpointDefinition.AuthSchemeNames.Count == 0;

  private static string Note(bool acceptsAgent, bool acceptsSession, bool hostHasAgentBearer, List<string> scopes)
  {
    string session = $"the browser session cookie ({SessionSchemeName})";
    if (!acceptsAgent)
    {
      return hostHasAgentBearer
        ? $"Requires {session}. An agent bearer token is not accepted."
        : $"Requires {session}.";
    }

    string bearer = scopes.Count switch
    {
      0 => $"an agent bearer token ({OpenApiBearerSecurity.SchemeName})",
      1 => $"an agent bearer with scope {scopes[0]} ({OpenApiBearerSecurity.SchemeName})",
      _ => $"an agent bearer with scopes {string.Join(", ", scopes)} ({OpenApiBearerSecurity.SchemeName})"
    };
    return acceptsSession
      ? $"Accepts {session} or {bearer}."
      : $"Requires {bearer}.";
  }
}
