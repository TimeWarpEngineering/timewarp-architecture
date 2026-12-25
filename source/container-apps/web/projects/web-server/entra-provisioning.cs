#region Purpose
// Reconcile one home application with delegated Graph access and stage verified OIDC settings.
#endregion

#region Design
// One private local volume per deployment. The exclusive lock spans read, compare and write.
// Graph uniqueName survives a lost create response. A lost password response is different:
// Graph can never return that secret again, so do not automatically issue a duplicate.
#endregion

namespace TimeWarp.Architecture.Web.Server;

public sealed class EntraProvisioning
{
  private const string Multiple = "AzureADMultipleOrgs";
  private const string Single = "AzureADMyOrg";
  private readonly string FileName;
  private readonly byte[] Key;
  private readonly string Home;
  private readonly string Origin;
  private readonly string Bootstrap;
  private readonly string Baseline;
  private readonly EntraAuthenticationOptions OriginalEntraAuthenticationOptions;
  private readonly Microsoft.Extensions.Configuration.ConfigurationManager ConfigurationManager;
  private readonly string? Conflict;
  private readonly string? Activated;

  private sealed class Journal
  {
    public string Operation { get; set; } = Guid.NewGuid().ToString("N");
    public string? Source { get; set; }
    public string? Client { get; set; }
    public string? ObjectKey { get; set; }
    public string? Password { get; set; }
    public bool PasswordPending { get; set; }
    public string? PasswordKey { get; set; }
    public string Stage { get; set; } = "New";
  }

  public sealed record Plan(string Operation, string Stage, string Audience, string Action, string Revision,
    string Home, string? Client, string Callback, bool CreatePrincipal, bool AddPassword)
  {
    public bool CanApply => Action is "Create" or "Upgrade" or "Verify";
  }

  public EntraProvisioning(Microsoft.Extensions.Configuration.ConfigurationManager configurationManager)
  {
    ArgumentNullException.ThrowIfNull(configurationManager);
    ConfigurationManager = configurationManager;
    IConfigurationSection configurationSection = configurationManager.GetSection("EntraProvisioning");
    Home = Identifier(configurationSection["Home"]);
    Bootstrap = Identifier(configurationSection["ClientId"]);
    Origin = new Uri(configurationSection["Origin"]!, UriKind.Absolute).GetLeftPart(UriPartial.Authority);
    if (!Origin.StartsWith("https://", StringComparison.Ordinal) || Origin != configurationSection["Origin"] || Origin.Contains('@', StringComparison.Ordinal))
      throw new InvalidOperationException("Supply an exact HTTPS provisioning origin.");
    FileName = Path.Combine(configurationSection["Directory"]!, "entra.state");
    Key = Convert.FromBase64String(configurationSection["Key"]!);
    if (!Path.IsPathFullyQualified(FileName) || Key.Length != 32)
      throw new InvalidOperationException("Supply a private absolute directory and a 256-bit key.");
    OriginalEntraAuthenticationOptions = ReadOptions();
    if (!OriginalEntraAuthenticationOptions.CallbackPath.StartsWith('/', StringComparison.Ordinal) ||
        OriginalEntraAuthenticationOptions.CallbackPath is "/signin-provisioning-read" or "/signin-provisioning-write")
    {
      Conflict = "Verify target callback";
    }

    Baseline = Digest(new
    {
      Home, Bootstrap, Origin, OriginalEntraAuthenticationOptions.ClientId, OriginalEntraAuthenticationOptions.TenantId,
      OriginalEntraAuthenticationOptions.RegistrationHomeTenantId, OriginalEntraAuthenticationOptions.PublicOrigin,
      OriginalEntraAuthenticationOptions.Instance, OriginalEntraAuthenticationOptions.CallbackPath
    });
    if (OriginalEntraAuthenticationOptions.IsWired && (OriginalEntraAuthenticationOptions.HomeTenantId?.ToString() != Home ||
        !Guid.TryParse(OriginalEntraAuthenticationOptions.ClientId, out Guid client) || client == Guid.Empty ||
        client.ToString() == Bootstrap || string.IsNullOrWhiteSpace(OriginalEntraAuthenticationOptions.ClientSecret) ||
        OriginalEntraAuthenticationOptions.Instance.TrimEnd('/') != "https://login.microsoftonline.com" ||
        (!string.IsNullOrWhiteSpace(OriginalEntraAuthenticationOptions.PublicOrigin) && OriginalEntraAuthenticationOptions.PublicOrigin.TrimEnd('/') != Origin)))
    {
      Conflict = "Verify existing home, origin, client and credential";
    }

    try
    {
      Journal journal = Load();
      if (journal.Source != Baseline) Conflict = "Deployment settings changed";
      if (Conflict is null && journal.Stage == "Verified")
      {
        const string prefix = EntraAuthenticationOptions.SectionKey + ":";
        configurationManager.AddInMemoryCollection(new Dictionary<string, string?>
        {
          [prefix + "ClientId"] = journal.Client,
          [prefix + "ClientSecret"] = journal.Password ?? OriginalEntraAuthenticationOptions.ClientSecret,
          [prefix + "RegistrationHomeTenantId"] = Home,
          [prefix + "TenantId"] = "organizations",
          [prefix + "PublicOrigin"] = Origin,
          [prefix + "Instance"] = "https://login.microsoftonline.com/",
          [prefix + "CallbackPath"] = OriginalEntraAuthenticationOptions.CallbackPath
        });
        Activated = Digest(ReadOptions());
      }
    }
    catch (Exception exception) when (exception is IOException or CryptographicException or JsonException or UnauthorizedAccessException)
    {
      Conflict = "Restore the protected journal and key";
    }
  }

  private EntraAuthenticationOptions ReadOptions() =>
    ConfigurationManager.GetSection(EntraAuthenticationOptions.SectionKey).Get<EntraAuthenticationOptions>() ?? new();

  private static string Identifier(string? value) =>
    Guid.TryParse(value, out Guid identifier) && identifier != Guid.Empty
      ? identifier.ToString() : throw new InvalidOperationException("Expected a nonempty directory identifier");

  private static string Digest(object value) =>
    Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

  private Journal Load()
  {
    if (!File.Exists(FileName)) return new Journal { Source = Baseline };
    byte[] bytes = File.ReadAllBytes(FileName);
    if (bytes.Length < 29) throw new CryptographicException();
    byte[] plain = new byte[bytes.Length - 28];
    using AesGcm aesGcm = new(Key, 16);
    aesGcm.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), plain);
    return JsonSerializer.Deserialize<Journal>(plain) ?? throw new JsonException();
  }

  private void Save(Journal journal, string stage)
  {
    journal.Stage = stage;
    byte[] plain = JsonSerializer.SerializeToUtf8Bytes(journal);
    byte[] bytes = new byte[plain.Length + 28];
    RandomNumberGenerator.Fill(bytes.AsSpan(0, 12));
    using AesGcm aesGcm = new(Key, 16);
    aesGcm.Encrypt(bytes.AsSpan(0, 12), plain, bytes.AsSpan(28), bytes.AsSpan(12, 16));
    using (FileStream fileStream = new(FileName + ".next", FileMode.Create, FileAccess.Write, FileShare.None))
    {
      fileStream.Write(bytes);
      fileStream.Flush(true);
    }

    File.Move(FileName + ".next", FileName, true);
  }

  public string Status()
  {
    if (Conflict is not null) return Conflict;
    if (Activated is not null && !File.Exists(FileName)) return "Configuration drift";
    Journal journal = Load();
    if (journal.Source != Baseline || Digest(ReadOptions()) != (Activated ?? Digest(OriginalEntraAuthenticationOptions)))
      return "Configuration drift";
    if (journal.Stage != "Verified") return journal.Stage;
    return Activated is null ? "Restart required" : "Active";
  }

  public async Task<Plan> ReconcileAsync(HttpClient httpClient, string? confirmation, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    cancellationToken.ThrowIfCancellationRequested();
    await using FileStream fileStream = new(FileName + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
    string status = Status();
    if (Conflict is not null || status == "Configuration drift") throw new InvalidOperationException(status);
    Journal journal = Load();
    if (journal.Stage == "New") Save(journal, "Planned");
    string? client = journal.Client ?? (OriginalEntraAuthenticationOptions.IsWired ? Identifier(OriginalEntraAuthenticationOptions.ClientId) : null);
    string path = client is null ? $"applications(uniqueName='twa{journal.Operation}')" : $"applications(appId='{client}')";
    string callback = Origin + OriginalEntraAuthenticationOptions.CallbackPath;
    JsonNode? appJsonNode = await SendAsync(httpClient, HttpMethod.Get, path, null, cancellationToken);
    if (appJsonNode is null && client is not null) throw new InvalidOperationException("Target missing");
    string audience = appJsonNode?["signInAudience"]?.ToString() ?? "Unknown";
    (string action, bool supported) = appJsonNode is null ? ("Create", true) : audience switch
    {
      Multiple => ("Verify", true),
      Single => ("Upgrade", true),
      "AzureADandPersonalMicrosoftAccount" or "PersonalMicrosoftAccount" =>
        ("Unsupported audience, change the registration to an organizational audience", false),
      _ => ("Unknown audience, check Graph read access", false)
    };
    if (appJsonNode is not null)
    {
      Validate(appJsonNode, client, journal, callback);
      client = Identifier(appJsonNode["appId"]?.ToString());
      journal.ObjectKey = Identifier(appJsonNode["id"]?.ToString());
    }

    bool NeedsReconciliation(JsonNode? registrationJsonNode) => journal.PasswordPending &&
      (ConfigurationManager["EntraProvisioning:ReconciledOperation"] != journal.Operation ||
       registrationJsonNode?["passwordCredentials"]?.AsArray().All(itemJsonNode =>
         itemJsonNode?["displayName"]?.ToString() != journal.Operation) != true);
    if (supported && NeedsReconciliation(appJsonNode)) action = "Reconcile lost password before resuming";
    JsonNode? existingPrincipalJsonNode = client is null ? null :
      await SendAsync(httpClient, HttpMethod.Get, $"servicePrincipals(appId='{client}')", null, cancellationToken);
    bool createPrincipal = existingPrincipalJsonNode is null;
    bool addPassword = !OriginalEntraAuthenticationOptions.IsWired && journal.Password is null;
    string revision = Digest(new { journal.Operation, journal.Stage, appJsonNode, createPrincipal, addPassword, callback, Home, Baseline });
    if (confirmation is null || !supported)
      return new(journal.Operation, status, audience, action, revision, Home, client, callback, createPrincipal, addPassword);
    if (confirmation != revision) throw new InvalidOperationException("Plan changed");
    if (NeedsReconciliation(appJsonNode)) throw new InvalidOperationException("Reconcile password first");
    if (appJsonNode is null)
    {
      Save(journal, "Creating");
      await SendAsync(httpClient, HttpMethod.Patch, path, new
      {
        displayName = new Uri(Origin).Host, signInAudience = Multiple, web = new { redirectUris = new[] { callback } }
      }, cancellationToken);
    }
    else if (audience == Single)
    {
      Save(journal, "Upgrading");
      await SendAsync(httpClient, HttpMethod.Patch, $"applications/{Identifier(appJsonNode["id"]?.ToString())}",
        new { signInAudience = Multiple }, cancellationToken);
    }

    JsonNode verifiedJsonNode = await ReadBackAsync(httpClient, path, client, journal, callback, cancellationToken);
    journal.Client = Identifier(verifiedJsonNode["appId"]?.ToString());
    journal.ObjectKey = Identifier(verifiedJsonNode["id"]?.ToString());
    string principal = $"servicePrincipals(appId='{journal.Client}')";
    if (await SendAsync(httpClient, HttpMethod.Get, principal, null, cancellationToken) is null)
    {
      if (!createPrincipal) throw new InvalidOperationException("Principal changed");
      Save(journal, "Creating principal");
      await SendAsync(httpClient, HttpMethod.Post, "servicePrincipals", new { appId = journal.Client }, cancellationToken);
    }

    if (addPassword)
    {
      if (NeedsReconciliation(verifiedJsonNode))
      {
        throw new InvalidOperationException("Reconcile password first");
      }

      cancellationToken.ThrowIfCancellationRequested();
      journal.PasswordPending = true;
      Save(journal, "Issuing password");
      JsonNode? resultJsonNode;
      try
      {
        resultJsonNode = await SendAsync(httpClient, HttpMethod.Post, $"applications/{journal.ObjectKey}/addPassword",
          new { passwordCredential = new { displayName = journal.Operation, endDateTime = DateTimeOffset.UtcNow.AddDays(90) } }, CancellationToken.None);
      }
      catch (HttpRequestException httpRequestException) when
        ((int?)httpRequestException.StatusCode is >= 400 and < 500 and not 408)
      {
        journal.PasswordPending = false;
        Save(journal, "Password refused");
        throw;
      }

      journal.Password = resultJsonNode?["secretText"]?.ToString();
      journal.PasswordKey = Identifier(resultJsonNode?["keyId"]?.ToString());
      if (string.IsNullOrWhiteSpace(journal.Password)) throw new InvalidOperationException("Missing password");
      journal.PasswordPending = false;
      Save(journal, "Password stored");
    }

    verifiedJsonNode = await ReadBackAsync(httpClient, path, journal.Client, journal, callback, cancellationToken);
    if (journal.PasswordKey is not null && verifiedJsonNode["passwordCredentials"]?.AsArray().Any(itemJsonNode =>
        itemJsonNode?["keyId"]?.ToString() == journal.PasswordKey) != true)
    {
      throw new InvalidOperationException("Password readback failed");
    }

    JsonNode? principalJsonNode = await SendAsync(httpClient, HttpMethod.Get, principal, null, cancellationToken);
    if (principalJsonNode?["appId"]?.ToString() != journal.Client) throw new InvalidOperationException("Principal readback failed");
    cancellationToken.ThrowIfCancellationRequested();
    Save(journal, "Verified");
    return new(journal.Operation, Status(), Multiple, "Verified", "", Home, journal.Client, callback, false, false);
  }

  private void Validate(JsonNode appJsonNode, string? client, Journal journal, string callback)
  {
    string actual = Identifier(appJsonNode["appId"]?.ToString());
    string objectKey = Identifier(appJsonNode["id"]?.ToString());
    if (actual == Bootstrap || (client is not null && actual != client) ||
        (journal.ObjectKey is not null && objectKey != journal.ObjectKey) ||
        appJsonNode["web"]?["redirectUris"]?.AsArray().Any(itemJsonNode => itemJsonNode?.ToString() == callback) != true)
    {
      throw new InvalidOperationException("Registration or redirect drift");
    }
  }

  private async Task<JsonNode> ReadBackAsync(HttpClient httpClient, string path, string? client, Journal journal,
    string callback, CancellationToken cancellationToken)
  {
    JsonNode? appJsonNode = await SendAsync(httpClient, HttpMethod.Get, path, null, cancellationToken);
    if (appJsonNode?["signInAudience"]?.ToString() != Multiple) throw new InvalidOperationException("Audience readback failed");
    Validate(appJsonNode, client, journal, callback);
    return appJsonNode;
  }

  private static async Task<JsonNode?> SendAsync(HttpClient httpClient, HttpMethod httpMethod, string path, object? body,
    CancellationToken cancellationToken)
  {
    using HttpRequestMessage httpRequestMessage = new(httpMethod, new Uri("https://graph.microsoft.com/v1.0/" + path));
    if (body is not null) httpRequestMessage.Content = JsonContent.Create(body);
    if (httpMethod == HttpMethod.Patch && path.Contains("uniqueName", StringComparison.Ordinal))
      httpRequestMessage.Headers.Add("Prefer", "create-if-missing");
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken);
    if (httpMethod == HttpMethod.Get && httpResponseMessage.StatusCode == HttpStatusCode.NotFound) return null;
    httpResponseMessage.EnsureSuccessStatusCode();
    if (httpResponseMessage.StatusCode == HttpStatusCode.NoContent) return null;
    return JsonNode.Parse(await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken));
  }
}
