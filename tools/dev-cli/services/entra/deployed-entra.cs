#region Purpose
// Plan, apply and check the ACA sign-in registration without exposing a credential to the shell.
#endregion

#region Design
// Persist a key id with the password in one stdin write. An interrupted reset leaves a named
// credential on the registration. Reconcile only our own uncommitted key before retrying.
// The default name follows template substitution and remains stable across origin changes.
#endregion

namespace DevCli.Services;

internal sealed class DeployedEntra(
  Func<string, string[], string?, Task<string>> run,
  Action<string> print)
{
  internal const string Graph = "00000003-0000-0000-c000-000000000000";
  internal const string ReadUsers = "df021288-bdef-4463-88db-98f22de89214";
  private const string CredentialName = "EntraSetup:Credential";
  private const string PendingClient = "EntraSetup:PendingClient";
  private const string PendingName = "EntraSetup:PendingCredential";
  internal const string MissingAz = "Install Azure CLI (winget install Microsoft.AzureCLI or sudo apt install azure-cli), then run az login.";
  private const string Prefix = "Parameters:entra-";
  private const string Key = "EntraSetup:KeyId";
  private const string Single = "AzureADMyOrg";
  private const string Multiple = "AzureADMultipleOrgs";

  internal static string? ModeError(string? target, bool redirect, string? audience, bool yes) =>
    target is not null && redirect ? "Remove --redirect-uri for deployed setup. Use --public-origin instead." :
    target is null && audience is not null ? "Remove --audience or supply --target aca or aca-neon." :
    target is null && yes ? "Remove --yes for local setup. Use --dry-run to preview." : null;

  internal static string AzureError(string[] arguments, string error)
  {
    if (arguments is ["ad", "app", "credential", "reset", ..])
      return "Credential creation failed. Check app ownership and retry dev entra setup.";
    string action = arguments switch
    {
      ["ad", "app", "show", ..] => "Check the stored registration. If missing, run dev entra setup with --name <dedicated-site-name>.",
      ["account", ..] => "Run az login with an authorized account and retry.",
      ["containerapp", ..] => "Check Azure__ResourceGroup and Azure__SubscriptionId with az containerapp list.",
      _ => "Check permissions and retry dev entra setup."
    };
    return $"Azure CLI failed during {arguments[0]}. {error.Trim()} {action}";
  }

  private async Task<JsonNode> AzAsync(params string[] arguments)
  {
    string json = await run("az", [.. arguments, "--only-show-errors", "-o", "json"], null);
    return string.IsNullOrWhiteSpace(json) ? new JsonObject() : JsonNode.Parse(json) ?? new JsonObject();
  }

  internal async Task ExecuteAsync(string target, string? tenant, string? origin, string? name,
    string? audience, bool sync, bool apply, bool status, bool azAvailable = true, bool newSecret = false)
  {
    if (target is not ("aca" or "aca-neon"))
      throw new InvalidOperationException("Only --target aca and --target aca-neon deploy the supported web-server container app.");
    if (!azAvailable) throw new InvalidOperationException(MissingAz);
    string[] project = ["--project", AspireRun.AppHostProject];
    Dictionary<string, string> settings = EntraUserSecrets.ParseUserSecretsList(
      await run("dotnet", ["user-secrets", "list", .. project], null));
    string? Stored(string field) => settings.GetValueOrDefault(Prefix + field);
    string? saved = Stored("client-id");
    if (status)
    {
      origin = Stored("public-origin");
      if (string.IsNullOrWhiteSpace(saved) || string.IsNullOrWhiteSpace(origin))
        throw new InvalidOperationException($"No complete AppHost setup stored. Run dev entra setup --target {target} --public-origin https://site.example");
    }

    if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) || uri.Scheme != "https" || uri.IsLoopback ||
        uri.GetLeftPart(UriPartial.Authority) != origin?.TrimEnd('/') || uri.UserInfo.Length != 0)
    {
      throw new InvalidOperationException("Supply --public-origin https://site.example with no path or localhost.");
    }

    origin = uri.GetLeftPart(UriPartial.Authority);
    string callback = origin + EntraSetup.CallbackPath;
    JsonNode accountJsonNode = await AzAsync("account", "show");
    string home = accountJsonNode["tenantId"]?.ToString() ?? "";
    tenant ??= Stored("tenant-id");
    if (!Guid.TryParse(home, out _) || (!string.IsNullOrEmpty(tenant) && !string.Equals(home, tenant, StringComparison.OrdinalIgnoreCase)))
    {
      throw new InvalidOperationException($"Wrong tenant. Run az login --tenant {tenant} and retry.");
    }

    JsonNode? appJsonNode;
    if (name is null && Guid.TryParse(saved, out Guid storedClient))
    {
      appJsonNode = await AzAsync("ad", "app", "show", "--id", storedClient.ToString());
      name = appJsonNode["displayName"]?.ToString();
      if (name is null || !string.Equals(saved, appJsonNode["appId"]?.ToString(), StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Stored registration missing. Review --name <dedicated-site-name>.");
    }
    else
    {
      name ??= settings.GetValueOrDefault("EntraSetup:Name") ?? $"TimeWarp.Architecture {target}";
      JsonNode[] matches = (await AzAsync("ad", "app", "list", "--display-name", name)).AsArray()
        .OfType<JsonNode>().Where(candidateJsonNode => candidateJsonNode["displayName"]?.ToString() == name).ToArray();
      if (matches.Length > 1)
        throw new InvalidOperationException($"Several registrations match. Use dev entra setup --target {target} --name <unique-name> --public-origin {origin}");
      appJsonNode = matches.SingleOrDefault();
    }

    string? id = appJsonNode?["appId"]?.ToString();
    string[] redirects = appJsonNode?["web"]?["redirectUris"]?.AsArray().Select(nodeJsonNode => nodeJsonNode!.ToString()).ToArray() ?? [];
    if (name == EntraSetup.DefaultDisplayName || redirects.Any(value => new Uri(value).IsLoopback))
    {
      throw new InvalidOperationException("Development registration. Use --name <dedicated-site-name>.");
    }

    string? current = appJsonNode?["signInAudience"]?.ToString();
    string desired = audience switch
    {
      "home" => Single, "any" => Multiple, null => current ?? Single,
      _ => throw new InvalidOperationException("Use --audience home or --audience any.")
    };
    bool principal = id != null && (await AzAsync("ad", "sp", "list", "--filter", $"appId eq '{id}'")).AsArray().Count > 0;
    bool permission = appJsonNode?["requiredResourceAccess"]?.AsArray().Any(resourceJsonNode =>
      resourceJsonNode?["resourceAppId"]?.ToString() == Graph && resourceJsonNode["resourceAccess"]!.AsArray().Any(accessJsonNode =>
        accessJsonNode?["id"]?.ToString() == ReadUsers && accessJsonNode["type"]?.ToString() == "Role")) == true;
    string? credential = settings.GetValueOrDefault(CredentialName);
    JsonNode[] keys = credential is null ? [] : Keys(appJsonNode, credential);
    JsonNode? activeJsonNode = keys.FirstOrDefault(keyJsonNode => keyJsonNode["keyId"]?.ToString() == settings.GetValueOrDefault(Key));
    bool sameClient = id != null && string.Equals(saved, id, StringComparison.OrdinalIgnoreCase);
    bool manual = sameClient && credential is null && !settings.ContainsKey(Key) && !string.IsNullOrWhiteSpace(Stored("client-secret"));
    string? pending = id != null && id == settings.GetValueOrDefault(PendingClient)
      ? settings.GetValueOrDefault(PendingName) : null;
    JsonNode[] unfinished = string.IsNullOrWhiteSpace(pending) || pending == credential ? [] : Keys(appJsonNode, pending);
    bool mint = newSecret || !manual && (!sameClient || string.IsNullOrWhiteSpace(Stored("client-secret")) ||
      !DateTimeOffset.TryParse(activeJsonNode?["endDateTime"]?.ToString(), CultureInfo.InvariantCulture, out DateTimeOffset end) ||
      end <= DateTimeOffset.UtcNow);
    bool add = !redirects.Contains(callback);
    print($"Tenant {home}. Registration {name} ({id ?? "create"}). Service principal {(principal ? "present" : "missing, create")}.");
    print($"Callback {(add ? "add" : "keep")} {callback}. Audience {current ?? "new"} -> {desired}.");
    print($"User.Read.All application: {(permission ? "present" : sync ? "add" : "absent")}.");
    print(manual && !mint ? "Keep the manually stored client secret. Verify its expiry against the credentials below." :
      mint ? $"Remove {unfinished.Length} unfinished credentials and append a new dev entra setup {target} credential for one year. Retire old credentials only after verifying the deploy." :
      $"Credential {credential}: keep until {activeJsonNode!["endDateTime"]}");
    foreach (JsonNode? otherJsonNode in appJsonNode?["passwordCredentials"]?.AsArray() ?? [])
    {
      if (otherJsonNode is null || (!mint && otherJsonNode == activeJsonNode)) continue;
      print($"Credential {otherJsonNode["displayName"] ?? "(unnamed)"} ({otherJsonNode["keyId"]}) expires {otherJsonNode["endDateTime"]}.");
    }

    print($"AppHost Parameters: entra-client-id={id ?? "new"}, entra-tenant-id={home}, entra-public-origin={origin}, entra-client-secret={(mint ? "set" : "keep")}.");
    if (status)
    {
      bool drift = add || !sameClient || !principal || mint || home != Stored("tenant-id") ||
        current != settings.GetValueOrDefault("EntraSetup:Audience") || (settings.GetValueOrDefault("EntraSetup:Sync") == "true" && !permission);
      print($"Stored client {saved}, audience {settings.GetValueOrDefault("EntraSetup:Audience")}, directory sync {settings.GetValueOrDefault("EntraSetup:Sync")}.");
      if (await CheckSiteAsync(settings, new AzureAccount(accountJsonNode["id"]?.ToString() ?? "", accountJsonNode["name"]?.ToString() ?? "")) || drift)
      {
        throw new InvalidOperationException($"Registration or deployment differs. Review dev entra setup --target {target} --public-origin {origin}");
      }

      print("Registration, AppHost and running site agree.");
      return;
    }

    if (id == null)
    {
      if ((await AzAsync("rest", "--url", "https://graph.microsoft.com/v1.0/policies/authorizationPolicy"))
        ["defaultUserRolePermissions"]?["allowedToCreateApps"]?.GetValue<bool>() != true &&
        !(await AzAsync("rest", "--url", "https://graph.microsoft.com/v1.0/me/transitiveMemberOf/microsoft.graph.directoryRole?$count=true", "--headers", "ConsistencyLevel=eventual"))
          ["value"]!.AsArray().Any(roleJsonNode => roleJsonNode?["displayName"]?.ToString() is "Application Developer" or "Application Administrator" or "Cloud Application Administrator" or "Global Administrator"))
      {
        throw new InvalidOperationException("Ask an Application Developer to run az login --tenant " + home + " and retry setup.");
      }
    }

    if (!apply) return;
    if (id == null)
    {
      appJsonNode = await AzAsync("ad", "app", "create", "--display-name", name, "--sign-in-audience", desired, "--web-redirect-uris", callback);
      id = appJsonNode["appId"]!.ToString();
    }
    else if (add || desired != current)
    {
      await AzAsync(["ad", "app", "update", "--id", id, "--sign-in-audience", desired, "--web-redirect-uris",
        .. EntraRedirectUris.UnionRedirectUris(redirects, [callback])]);
    }

    if (!principal) await AzAsync("ad", "sp", "create", "--id", id);
    if (sync && !permission)
      await AzAsync("ad", "app", "permission", "add", "--id", id, "--api", Graph, "--api-permissions", ReadUsers + "=Role");
    JsonObject valuesJsonObject = new()
    {
      [Prefix + "client-id"] = id, [Prefix + "tenant-id"] = home, [Prefix + "public-origin"] = origin,
      ["EntraSetup:Audience"] = desired, ["EntraSetup:Name"] = name, ["EntraSetup:Sync"] = sync || permission ? "true" : "false"
    };
    if (mint)
    {
      foreach (JsonNode keyJsonNode in unfinished)
        await AzAsync("ad", "app", "credential", "delete", "--id", id, "--key-id", keyJsonNode["keyId"]!.ToString());

      credential = $"dev entra setup {target} {Guid.NewGuid():N}";
      JsonObject pendingJsonObject = new() { [PendingClient] = id, [PendingName] = credential };
      await run("dotnet", ["user-secrets", "set", .. project], pendingJsonObject.ToJsonString());
      valuesJsonObject[PendingClient] = "";
      valuesJsonObject[PendingName] = "";
      valuesJsonObject[CredentialName] = credential;
      JsonNode resultJsonNode = await AzAsync("ad", "app", "credential", "reset", "--id", id, "--append", "--display-name", credential, "--years", "1");
      JsonNode issuedJsonNode = Keys(await AzAsync("ad", "app", "show", "--id", id), credential).Single();
      valuesJsonObject[Key] = issuedJsonNode["keyId"]!.ToString();
      valuesJsonObject[Prefix + "client-secret"] = resultJsonNode["password"]!.ToString();
      print($"Credential {credential} expires {issuedJsonNode["endDateTime"]}.");
    }

    if (valuesJsonObject.Any(pair => pair.Value!.ToString() != settings.GetValueOrDefault(pair.Key)))
      await run("dotnet", ["user-secrets", "set", .. project], valuesJsonObject.ToJsonString());
    if (sync) print(ConsentInstructions(home, id));
  }

  internal static string ConsentInstructions(string home, string id) =>
    $"Only a tenant administrator may grant organization-wide consent. Review API permissions at https://entra.microsoft.com/?tenantid={home}#view/Microsoft_AAD_RegisteredApps/ApplicationMenuBlade/~/CallAnAPI/appId/{id} " +
    $"or personally run az ad app permission admin-consent --id {id}. Agents must never grant consent.";

  private static JsonNode[] Keys(JsonNode? appJsonNode, string credential) => appJsonNode?["passwordCredentials"]?.AsArray()
    .OfType<JsonNode>().Where(keyJsonNode => keyJsonNode["displayName"]?.ToString() == credential).ToArray() ?? [];

  private async Task<bool> CheckSiteAsync(Dictionary<string, string> settings, AzureAccount azureAccount)
  {
    AzureSubscriptionChoice azureSubscriptionChoice = AspireDeployAzure.ChooseAzureSubscription(
      Environment.GetEnvironmentVariable(AspireDeployAzure.AzureSubscriptionIdVariable),
      settings.GetValueOrDefault(AspireDeployAzure.AzureSubscriptionIdConfigurationKey), azureAccount);
    string? group = Environment.GetEnvironmentVariable(AspireDeployAzure.AzureResourceGroupVariable) ?? settings.GetValueOrDefault(DeployAca.AzureResourceGroupConfigurationKey);
    if (string.IsNullOrWhiteSpace(group)) throw new InvalidOperationException("Set Azure__ResourceGroup and retry status.");
    JsonArray revisionsJsonArray = (await AzAsync("containerapp", "revision", "list", "--name", DeployOperate.WebServerResourceName,
      "--subscription", azureSubscriptionChoice.SubscriptionId, "--resource-group", group, "--query", "[?properties.active].properties.template.containers[0].env")).AsArray();
    bool mismatch = revisionsJsonArray.Count == 0;
    if (mismatch) print("No active Web.Server revision found.");
    foreach (JsonNode? revisionJsonNode in revisionsJsonArray)
    {
      foreach ((string field, string key) in new[] { ("ClientId", "client-id"), ("TenantId", "tenant-id"), ("PublicOrigin", "public-origin"), ("ClientSecret", "client-secret") })
      {
        JsonNode? itemJsonNode = revisionJsonNode!.AsArray().FirstOrDefault(entryJsonNode => entryJsonNode?["name"]?.ToString() == "Authentication__Entra__" + field);
        if (key == "client-secret" ? itemJsonNode?["secretRef"] == null : itemJsonNode?["value"]?.ToString() != settings.GetValueOrDefault(Prefix + key))
        {
          print($"Active Web.Server revision differs: {field}.");
          mismatch = true;
        }
      }
    }

    return mismatch;
  }
}
