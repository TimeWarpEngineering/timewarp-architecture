#region Purpose
// Read a complete home directory with an application token before any account writes.
#endregion

#region Design
// Use a private client without request logging or redirects. Reject partial rows, duplicate
// objects, repeated pages and continuations outside Graph before trusting absence as departure.
#endregion

namespace TimeWarp.Architecture.Web.Server;

public sealed record DirectoryPerson(
  [ExternalId("Microsoft Entra object identifier.")] Guid Id, string? DisplayName, string? Mail,
  string? UserPrincipalName, string? JobTitle, string? Department, string? OfficeLocation,
  bool AccountEnabled, string UserType, int Licences);

public interface IDirectoryInclusion
{
  string? SkipReason(DirectoryPerson directoryPerson);
}

internal sealed class LicensedMembers : IDirectoryInclusion
{
  public string? SkipReason(DirectoryPerson directoryPerson) => directoryPerson switch
  {
    { AccountEnabled: false } => "Disabled",
    { UserType: var kind } when string.Equals(kind, "Guest", StringComparison.OrdinalIgnoreCase) => "Guest",
    { Licences: 0 } => "No licence",
    _ => null
  };
}

internal sealed class DirectoryReader(HttpClient httpClient, TimeProvider timeProvider)
{
  private const string Users = "https://graph.microsoft.com/v1.0/users?$top=999&$select=id,displayName,mail,userPrincipalName,jobTitle,department,officeLocation,accountEnabled,assignedLicenses,userType";

  internal async Task<List<DirectoryPerson>> ReadAsync(EntraAuthenticationOptions entraAuthenticationOptions, CancellationToken cancellationToken)
  {
    using JsonDocument tokenJsonDocument = await RequestAsync(() => new HttpRequestMessage(HttpMethod.Post,
      $"https://login.microsoftonline.com/{entraAuthenticationOptions.HomeTenantId:D}/oauth2/v2.0/token")
    {
      Content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
        ["client_id"] = entraAuthenticationOptions.ClientId, ["client_secret"] = entraAuthenticationOptions.ClientSecret!,
        ["grant_type"] = "client_credentials", ["scope"] = "https://graph.microsoft.com/.default"
      })
    }, cancellationToken);
    string bearer = tokenJsonDocument.RootElement.GetProperty("access_token").GetString() ?? throw new JsonException();
    List<DirectoryPerson> people = [];
    HashSet<Guid> seen = [];
    HashSet<string> pages = [];
    string? next = Users;
    while (next is not null)
    {
      if (!pages.Add(next) || !Uri.TryCreate(next, UriKind.Absolute, out Uri? uri) ||
          uri.Scheme != Uri.UriSchemeHttps || uri.Host != "graph.microsoft.com" || !uri.IsDefaultPort ||
          uri.AbsolutePath != "/v1.0/users")
      {
        throw new JsonException();
      }

      using JsonDocument jsonDocument = await RequestAsync(() => new HttpRequestMessage(HttpMethod.Get, uri)
      {
        Headers = { Authorization = new AuthenticationHeaderValue("Bearer", bearer) }
      }, cancellationToken);
      foreach (JsonElement row in jsonDocument.RootElement.GetProperty("value").EnumerateArray())
      {
        Guid key = row.GetProperty("id").GetGuid();
        if (key == Guid.Empty || !seen.Add(key)) throw new JsonException();
        string? Field(string name) => row.GetProperty(name).GetString();
        people.Add(new(key, Field("displayName"), Field("mail"), Field("userPrincipalName"),
          Field("jobTitle"), Field("department"), Field("officeLocation"), row.GetProperty("accountEnabled").GetBoolean(),
          Field("userType") ?? throw new JsonException(), row.GetProperty("assignedLicenses").GetArrayLength()));
      }

      next = jsonDocument.RootElement.TryGetProperty("@odata.nextLink", out JsonElement link)
        ? link.GetString() ?? throw new JsonException() : null;
    }

    return people;
  }

  private async Task<JsonDocument> RequestAsync(Func<HttpRequestMessage> create, CancellationToken cancellationToken)
  {
    for (int attempt = 0; ; attempt++)
    {
      using HttpRequestMessage httpRequestMessage = create();
      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken);
      if (httpResponseMessage.StatusCode != HttpStatusCode.TooManyRequests || attempt >= 3)
      {
        if (!httpResponseMessage.IsSuccessStatusCode)
        {
          throw new HttpRequestException("Directory request failed.", null,
            httpRequestMessage.Method == HttpMethod.Post && httpResponseMessage.StatusCode == HttpStatusCode.BadRequest
              ? HttpStatusCode.Unauthorized : httpResponseMessage.StatusCode);
        }

        return JsonDocument.Parse(await httpResponseMessage.Content.ReadAsByteArrayAsync(cancellationToken));
      }

      RetryConditionHeaderValue? retryConditionHeaderValue = httpResponseMessage.Headers.RetryAfter;
      TimeSpan delay = retryConditionHeaderValue?.Delta ?? retryConditionHeaderValue?.Date - timeProvider.GetUtcNow() ?? TimeSpan.FromSeconds(1 << attempt);
      if (delay > TimeSpan.Zero) await Task.Delay(delay, timeProvider, cancellationToken);
    }
  }
}
