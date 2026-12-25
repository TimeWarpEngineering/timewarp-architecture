#region Purpose
// Simulate Graph registrations, credentials and interrupted directory writes for Entra provisioning tests.
#endregion

namespace EntraProvisioningTests;

internal sealed class DirectoryHandler : HttpMessageHandler
{
  internal readonly string Client = Guid.NewGuid().ToString();
  internal readonly string ObjectKey = Guid.NewGuid().ToString();
  internal readonly string PasswordKey = Guid.NewGuid().ToString();
  internal string? Audience;
  internal bool Principal;
  internal int Passwords;
  internal int Writes;
  internal bool LoseCreate;
  internal bool FailRead;
  internal bool LosePassword;
  internal string? PasswordName;
  internal HttpStatusCode? PasswordRefusalHttpStatusCode;
  internal CancellationTokenSource? DisconnectCancellationTokenSource;
  internal HttpStatusCode? DeniedHttpStatusCode;

  internal async Task<string> SignInAsync(IConfiguration configuration, SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy,
    [ExternalId("Synthetic work directory.")] Guid tenantId)
  {
    string authority = configuration["Authentication:Entra:TenantId"]!;
    if ((Audience == "AzureADMyOrg" || authority != "organizations") &&
        tenantId.ToString() != configuration["EntraProvisioning:Home"])
    {
      return "AADSTS50020";
    }

    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(tenantId));
    string header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
    string payload = Base64UrlEncoder.Encode(JsonSerializer.Serialize(new { iss = issuer, tid = tenantId }));
    JsonWebToken jsonWebToken = new($"{header}.{payload}.");
    EntraIssuerValidator.Validate(issuer, jsonWebToken, new TokenValidationParameters()).ShouldBe(issuer);
    EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, tenantId);
    return entraSignInDecision.Allowed ? "Accepted" : "Denied";
  }

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
  {
    string path = httpRequestMessage.RequestUri!.AbsolutePath;
    httpRequestMessage.RequestUri.Host.ShouldBe("graph.microsoft.com");
    if (DeniedHttpStatusCode.HasValue) return new(DeniedHttpStatusCode.Value);
    if (httpRequestMessage.Method == HttpMethod.Get)
    {
      if (FailRead) return new(HttpStatusCode.ServiceUnavailable);
      if (path.Contains("servicePrincipals", StringComparison.Ordinal))
        return Principal ? Response(new { appId = Client }) : new(HttpStatusCode.NotFound);
      if (Audience is null) return new(HttpStatusCode.NotFound);
      return Response(new
      {
        id = ObjectKey, appId = Client, signInAudience = Audience,
        web = new { redirectUris = new[] { "https://example.test/signin-oidc", "https://second.test/" } },
        passwordCredentials = Passwords == 0 ? Array.Empty<object>() : [new { keyId = PasswordKey, displayName = PasswordName }]
      });
    }

    Writes++;
    if (path.EndsWith("addPassword", StringComparison.Ordinal))
    {
      if (PasswordRefusalHttpStatusCode.HasValue) return new(PasswordRefusalHttpStatusCode.Value);
      DisconnectCancellationTokenSource?.Cancel();
      cancellationToken.ThrowIfCancellationRequested();
      PasswordName = JsonNode.Parse(await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken))!["passwordCredential"]!["displayName"]!.ToString();
      Passwords++;
      if (LosePassword) throw new HttpRequestException();
      FailRead = DisconnectCancellationTokenSource is null;
      return Response(new { keyId = PasswordKey, secretText = "synthetic-password" });
    }

    if (path.EndsWith("servicePrincipals", StringComparison.Ordinal))
    {
      Principal = true;
      return Response(new { appId = Client });
    }

    string body = await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken);
    if (Audience is null)
    {
      path.ShouldContain("uniqueName");
      body.ShouldContain("https://example.test/signin-oidc");
    }
    else
    {
      path.ShouldEndWith(ObjectKey);
      body.ShouldBe("{\"signInAudience\":\"AzureADMultipleOrgs\"}");
    }

    Audience = "AzureADMultipleOrgs";
    if (LoseCreate) throw new HttpRequestException();
    return new(HttpStatusCode.NoContent);
  }

  private static HttpResponseMessage Response(object value) =>
    new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value)) };
}
