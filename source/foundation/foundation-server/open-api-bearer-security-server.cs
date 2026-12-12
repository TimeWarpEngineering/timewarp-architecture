#region Purpose
// Builds the JWTBearerAuth scheme, the scopes an agent-token operation requires, and its bearer failure responses.
#endregion

#region Design
// JWTBearerAuth is the scheme name Scalar and the reviewer guide look up. FastEndpoints'
// automatic scheme and AddAuth stay off (see CommonServerModule); OpenApiOperationSecurity
// adds this scheme to the components.
// The host passes OpenApiAgentBearer: the scheme name and the policy → scope map. This
// file has no product policy names, scope strings, or scheme name.
// Scopes are the OpenAPI reading of the policy already on the endpoint, not Roles and
// not runtime Scopes checks. An unmapped policy still requires the bearer and an empty
// scope list.
// 401 and 403 bodies are application/problem+json and reference the one SharedProblemDetails
// component (OpenApiProblemDetails), which is what the bearer handlers write. WWW-Authenticate follows RFC 6750 when
// the bearer handler challenges, and is omitted on a handler-level 401 or 403. An existing
// response description is kept and the bearer note is appended. The header is not required.
// OpenApiOperationSecurity decides which operations accept the bearer and writes
// operation.Security; this file supplies the scheme, the scopes, and the failure responses.
// How to obtain a token, and the configured lifetime, are not written here. The web host
// appends that paragraph when the document is built (OpenApiAgentReviewerGuide), because
// this file does not know the ceremony operation names or AgentTokenOptions.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiBearerSecurity
{
  internal const string SchemeName = "JWTBearerAuth";

  private const string WwwAuthenticate = "WWW-Authenticate";

  private const string UnauthorizedDescription =
    "Missing or rejected agent bearer, or a handler-level 401. The body is application/problem+json. "
    + "WWW-Authenticate is present for a bearer challenge and absent on a handler-level 401.";

  private const string ForbiddenDescription =
    "Insufficient scope from the bearer handler, or a handler-level 403. The body is application/problem+json. "
    + "WWW-Authenticate is Bearer error=\"insufficient_scope\" only when the scope is missing, "
    + "and is absent on a handler-level 403.";

  private const string UnauthorizedHeader =
    "Present for an RFC 6750 challenge only. Bearer when no credential was presented; "
    + "Bearer error=\"invalid_token\" when a presented bearer was rejected. Absent on a handler-level 401.";

  private const string ForbiddenHeader =
    "Present only when the bearer lacks the required scope. The value is Bearer error=\"insufficient_scope\". "
    + "Absent on a handler-level 403.";

  internal static OpenApiSecurityScheme CreateScheme(IReadOnlyCollection<string> scopes)
  {
    ArgumentNullException.ThrowIfNull(scopes);
    List<string> ordered = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (string scope in scopes)
    {
      if (!string.IsNullOrWhiteSpace(scope) && seen.Add(scope))
      {
        ordered.Add(scope);
      }
    }

    ordered.Sort(StringComparer.Ordinal);
    string scopeSentence = ordered.Count == 0
      ? "Operations name the required scope."
      : "Known scopes: " + string.Join(", ", ordered) + ".";

    return new OpenApiSecurityScheme
    {
      Type = SecuritySchemeType.Http,
      Scheme = "bearer",
      Description =
        "Opaque agent access token bound to the issuing agent key (RFC 9449 DPoP). "
        + "Send it as Authorization: Bearer and a DPoP header signed by that key. "
        + scopeSentence + " "
        + "401 and 403 bodies are application/problem+json. "
        + "401 WWW-Authenticate is Bearer when no credential was presented, "
        + "Bearer error=\"invalid_token\" when a presented bearer was rejected, "
        + "or DPoP error=\"invalid_dpop_proof\" algs=\"ES256\" when the token is valid but the proof is missing, stale, replayed, or mismatched. "
        + "403 WWW-Authenticate is Bearer error=\"insufficient_scope\" only when the scope is missing, "
        + "and is absent on a handler-level 403."
    };
  }

  internal static List<string> ScopesFor(EndpointDefinition endpointDefinition, OpenApiAgentBearer openApiAgentBearer)
  {
    HashSet<string> scopes = new(StringComparer.Ordinal);
    if (endpointDefinition.AllowedScopes is not null)
    {
      foreach (string scope in endpointDefinition.AllowedScopes)
      {
        if (!string.IsNullOrWhiteSpace(scope))
        {
          scopes.Add(scope);
        }
      }
    }

    if (endpointDefinition.PreBuiltUserPolicies is not null)
    {
      foreach (string policy in endpointDefinition.PreBuiltUserPolicies)
      {
        if (openApiAgentBearer.PolicyScopes.TryGetValue(policy, out string? scope))
        {
          scopes.Add(scope);
        }
      }
    }

    List<string> ordered = [.. scopes];
    ordered.Sort(StringComparer.Ordinal);
    return ordered;
  }

  internal static void DocumentBearerFailures(OpenApiOperation openApiOperation, EndpointDefinition endpointDefinition, IOpenApiSchema problemOpenApiSchema)
  {
    ArgumentNullException.ThrowIfNull(openApiOperation);
    ArgumentNullException.ThrowIfNull(endpointDefinition);
    ArgumentNullException.ThrowIfNull(problemOpenApiSchema);
    DocumentBearerFailure(openApiOperation, endpointDefinition, problemOpenApiSchema, "401", UnauthorizedDescription, UnauthorizedHeader);
    DocumentBearerFailure(openApiOperation, endpointDefinition, problemOpenApiSchema, "403", ForbiddenDescription, ForbiddenHeader);
  }

  private static void DocumentBearerFailure
  (
    OpenApiOperation openApiOperation,
    EndpointDefinition endpointDefinition,
    IOpenApiSchema problemOpenApiSchema,
    string statusCode,
    string description,
    string headerDescription
  )
  {
    openApiOperation.Responses ??= new OpenApiResponses();
    OpenApiResponse openApiResponse;
    if (openApiOperation.Responses.TryGetValue(statusCode, out IOpenApiResponse? existingOpenApiResponse) && existingOpenApiResponse is OpenApiResponse concreteOpenApiResponse)
    {
      openApiResponse = concreteOpenApiResponse;
    }
    else
    {
      openApiResponse = new OpenApiResponse();
      openApiOperation.Responses[statusCode] = openApiResponse;
    }

    string? described = openApiResponse.Description;
    if (string.IsNullOrEmpty(described)
      && int.TryParse(statusCode, out int status)
      && endpointDefinition.EndpointSummary?.Responses.TryGetValue(status, out string? summaryDescription) == true)
    {
      described = summaryDescription;
    }

    openApiResponse.Description = AppendNote(described, description);
    OpenApiProblemDetails.SetContent(openApiResponse, problemOpenApiSchema);

    openApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
    if (openApiResponse.Headers.TryGetValue(WwwAuthenticate, out IOpenApiHeader? existingOpenApiHeader) && existingOpenApiHeader is OpenApiHeader openApiHeader)
    {
      openApiHeader.Required = false;
      openApiHeader.Description = AppendNote(openApiHeader.Description, headerDescription);
      return;
    }

    openApiResponse.Headers[WwwAuthenticate] = new OpenApiHeader
    {
      Required = false,
      Description = headerDescription,
      Schema = new OpenApiSchema { Type = JsonSchemaType.String }
    };
  }

  internal static string AppendNote(string? existing, string note)
  {
    if (string.IsNullOrEmpty(existing))
    {
      return note;
    }

    if (existing.Contains(note, StringComparison.Ordinal))
    {
      return existing;
    }

    return existing.TrimEnd() + " " + note;
  }
}
