#region Purpose
// Map an Entra tenant lookup to a response or a distinct problem.
#endregion

#region Design
// The resolver already logged network failure, timeout, unexpected status, and unexpected
// issuer. For a domain match or a supplied id, optional Graph enrichment uses the existing
// sign-in client secret. Token and Graph requests share DefaultLookupTimeout (10 seconds).
// Failure or missing permission leaves the original result without a name. Caller cancellation propagates.
// Not-found is 404.
// Network failure is 503. Timeout is 504. Unexpected status and unexpected issuer are 502.
// Invalid domain is 400. None of these is a null response. Validation of the query still
// runs in FluentValidationBehavior before Handle.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.ResolveEntraTenant;

public sealed class ResolveEntraTenant
{
  [CrossSliceReference(typeof(EntraAuthenticationOptions), "Optional Graph lookup uses the existing sign-in registration.")]
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly EntraTenantResolver EntraTenantResolver;

    private readonly EntraAuthenticationOptions EntraAuthenticationOptions;
    private readonly IHttpClientFactory HttpClientFactory;

    public Handler(EntraTenantResolver entraTenantResolver, IOptions<EntraAuthenticationOptions> options, IHttpClientFactory httpClientFactory)
    {
      ArgumentNullException.ThrowIfNull(options);
      EntraAuthenticationOptions = options.Value;
      HttpClientFactory = httpClientFactory;
      EntraTenantResolver = entraTenantResolver;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      if (Guid.TryParse(query.Domain, out Guid id) && id != Guid.Empty)
      {
        return await EnrichAsync(new Response(id, null), cancellationToken).ConfigureAwait(false);
      }

      EntraTenantLookupResult entraTenantLookupResult = await EntraTenantResolver.ResolveAsync(query.Domain, cancellationToken)
        .ConfigureAwait(false);
      return entraTenantLookupResult.EntraTenantLookupOutcome switch
      {
        EntraTenantLookupOutcome.Found => await EnrichAsync(new Response(entraTenantLookupResult.TenantId, entraTenantLookupResult.Domain ?? query.Domain), cancellationToken).ConfigureAwait(false),
        EntraTenantLookupOutcome.NotFound => NotFound(entraTenantLookupResult.Domain),
        EntraTenantLookupOutcome.InvalidDomain => InvalidDomain(entraTenantLookupResult.Domain),
        EntraTenantLookupOutcome.NetworkFailure => NetworkFailure(entraTenantLookupResult.Domain),
        EntraTenantLookupOutcome.Timeout => TimedOut(entraTenantLookupResult.Domain),
        EntraTenantLookupOutcome.UnexpectedStatus => UnexpectedStatus(entraTenantLookupResult.Domain),
        EntraTenantLookupOutcome.UnexpectedIssuer => UnexpectedIssuer(entraTenantLookupResult.Domain),
        _ => UnexpectedIssuer(entraTenantLookupResult.Domain),
      };
    }

    private async Task<Response> EnrichAsync(Response fallbackResponse, CancellationToken cancellationToken)
    {
      if (EntraAuthenticationOptions.HomeTenantId is not { } home || !EntraAuthenticationOptions.IsWired || string.IsNullOrWhiteSpace(EntraAuthenticationOptions.ClientSecret))
      {
        return fallbackResponse;
      }

      using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      deadlineCancellationTokenSource.CancelAfter(EntraTenantResolver.DefaultLookupTimeout);
      try
      {
        using HttpClient httpClient = HttpClientFactory.CreateClient(EntraTenantResolver.HttpClientName);
        using var formUrlEncodedContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
          ["client_id"] = EntraAuthenticationOptions.ClientId,
          ["client_secret"] = EntraAuthenticationOptions.ClientSecret,
          ["scope"] = "https://graph.microsoft.com/.default",
          ["grant_type"] = "client_credentials"
        });
        using HttpResponseMessage tokenHttpResponseMessage = await httpClient.PostAsync(
          new Uri($"https://login.microsoftonline.com/{home:D}/oauth2/v2.0/token"), formUrlEncodedContent, deadlineCancellationTokenSource.Token).ConfigureAwait(false);
        if (!tokenHttpResponseMessage.IsSuccessStatusCode)
        {
          return fallbackResponse;
        }

        using var credentialsJsonDocument = JsonDocument.Parse(await tokenHttpResponseMessage.Content.ReadAsStringAsync(deadlineCancellationTokenSource.Token).ConfigureAwait(false));
        if (ReadString(credentialsJsonDocument.RootElement, "access_token") is not { } bearer)
        {
          return fallbackResponse;
        }

        using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get,
          new Uri($"https://graph.microsoft.com/v1.0/tenantRelationships/findTenantInformationByTenantId(tenantId='{fallbackResponse.TenantId:D}')"));
        httpRequestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
        using HttpResponseMessage graphHttpResponseMessage = await httpClient.SendAsync(httpRequestMessage, deadlineCancellationTokenSource.Token).ConfigureAwait(false);
        if (!graphHttpResponseMessage.IsSuccessStatusCode)
        {
          return fallbackResponse;
        }

        using var infoJsonDocument = JsonDocument.Parse(await graphHttpResponseMessage.Content.ReadAsStringAsync(deadlineCancellationTokenSource.Token).ConfigureAwait(false));
        if (!Guid.TryParse(ReadString(infoJsonDocument.RootElement, "tenantId"), out Guid returned) || returned != fallbackResponse.TenantId)
        {
          return fallbackResponse;
        }

        EntraTenantIds.TryNormalizeDomain(ReadString(infoJsonDocument.RootElement, "defaultDomainName"), out string? domain);
        return new Response(returned, fallbackResponse.Domain ?? domain, ReadString(infoJsonDocument.RootElement, "displayName"));
      }
      catch (Exception exception) when (!cancellationToken.IsCancellationRequested
        && exception is HttpRequestException or OperationCanceledException or JsonException or FormatException)
      {
        return fallbackResponse;
      }
    }

    private static string? ReadString(JsonElement element, string property) =>
      element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement value)
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
  }

  private static SharedProblemDetails NotFound(string? domain) => new()
  {
    Title = "Organization not found",
    Status = 404,
    Detail = $"No organization was found for '{domain}'."
  };

  private static SharedProblemDetails InvalidDomain(string? domain) => new()
  {
    Title = "Invalid domain or organization ID",
    Status = 400,
    Detail = $"'{domain}' is not a domain or an organization ID."
  };

  private static SharedProblemDetails NetworkFailure(string? domain) => new()
  {
    Title = "Organization lookup failed",
    Status = 503,
    Detail = $"The lookup for '{domain}' did not complete. Try again."
  };

  private static SharedProblemDetails TimedOut(string? domain) => new()
  {
    Title = "Organization lookup timed out",
    Status = 504,
    Detail = $"The lookup for '{domain}' timed out. Try again."
  };

  private static SharedProblemDetails UnexpectedStatus(string? domain) => new()
  {
    Title = "Organization lookup failed",
    Status = 502,
    Detail = $"Microsoft could not complete the lookup for '{domain}'. Try again."
  };

  private static SharedProblemDetails UnexpectedIssuer(string? domain) => new()
  {
    Title = "Organization could not be verified",
    Status = 502,
    Detail = $"Microsoft could not confirm which organization owns '{domain}'."
  };
}
