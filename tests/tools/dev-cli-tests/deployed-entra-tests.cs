#region Purpose
// Exercise deployed setup with stateful Azure CLI and AppHost fixtures. No Azure account is used.
#endregion

namespace DeployedEntra_;

internal class Setup_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Setup_Given_>();

  private const string Home = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string Origin = "https://site.example";
  private const string Password = "fixture-password";

  public static async Task HandConfiguredAcaShouldKeepRegistrationAndListCredentials()
  {
    const string client = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    List<string> log = [];
    string store = $"Parameters:entra-client-id = {client}\nParameters:entra-client-secret = {Password}";
    int writes = 0;
    Task<string> Capture(string executable, string[] arguments, string? input)
    {
      string line = executable + " " + string.Join(' ', arguments);
      log.Add(line);
      if (arguments[0] == "account") return Task.FromResult($$"""{"tenantId":"{{Home}}"}""");
      if (arguments[0] == "user-secrets")
      {
        if (arguments[1] == "list") return Task.FromResult(store);
        input.ShouldNotBeNull();
        input.ShouldNotContain("client-secret");
        foreach (KeyValuePair<string, JsonNode?> pair in JsonNode.Parse(input)!.AsObject())
          store += $"\n{pair.Key} = {pair.Value}";
        writes++;
        return Task.FromResult("");
      }

      if (arguments[1] == "sp" && arguments[2] == "list") return Task.FromResult("[{}]");
      if (arguments[2] != "show" || arguments[4] != client) throw new InvalidOperationException(line);
      return Task.FromResult($$"""
        {"appId":"{{client}}","displayName":"manual","signInAudience":"AzureADMyOrg",
         "web":{"redirectUris":["{{Origin}}/signin-oidc"]},
         "requiredResourceAccess":[{"resourceAppId":"{{DeployedEntra.Graph}}","resourceAccess":[{"id":"{{DeployedEntra.ReadUsers}}","type":"Role"}]}],
         "passwordCredentials":[{"keyId":"old","displayName":"previous","endDateTime":"2025-01-01"},
           {"keyId":"current","displayName":"operator","endDateTime":"2099-01-01"}]}
        """);
    }

    DeployedEntra deployedEntra = new(Capture, log.Add);
    Task Setup(bool apply) => deployedEntra.ExecuteAsync("aca", Home, Origin, null, null, true, apply, false);
    await Setup(false);
    writes.ShouldBe(0);
    log.ShouldContain("Credential previous (old) expires 2025-01-01.");
    log.ShouldContain("Credential operator (current) expires 2099-01-01.");
    await Setup(true);
    await Setup(true);
    writes.ShouldBe(1);
    string output = string.Join('\n', log);
    output.ShouldNotContain(Password);
    output.ShouldContain($"CallAnAPI/appId/{client}");
    output.ShouldContain($"az ad app permission admin-consent --id {client}");
    output.ShouldNotContain("/adminconsent");
    (await Should.ThrowAsync<InvalidOperationException>(() =>
      deployedEntra.ExecuteAsync("compose", Home, Origin, null, null, false, true, false))).Message.ShouldContain("aca-neon");
  }

  public static async Task InterruptedWriteShouldRecoverWithoutDuplicatesOrDisclosure()
  {
    List<string> log = [];
    string store = "";
    string credential = "";
    bool created = false;
    bool principal = false;
    bool issued = false;
    bool interrupt = true;
    bool drift = false;
    int writes = 0;
    string callback = Origin + "/signin-oidc";
    string Registration() => $$"""
      {"appId":"client","displayName":"site","signInAudience":"AzureADMyOrg",
       "web":{"redirectUris":["{{callback}}"]},"passwordCredentials":[{{(issued ? $$"""
         {"keyId":"key","displayName":"{{credential}}","endDateTime":"2099-01-01T00:00:00Z"}
         """ : "")}}]}
      """;

    Task<string> Capture(string executable, string[] arguments, string? input)
    {
      string line = executable + " " + string.Join(' ', arguments);
      log.Add(line);
      if (arguments[1] == "list" && executable == "dotnet") return Task.FromResult(store);
      if (arguments[0] == "containerapp")
      {
        arguments.ShouldContain("--subscription");
        arguments[Array.IndexOf(arguments, "--subscription") + 1].ShouldBe(
          Environment.GetEnvironmentVariable("Azure__SubscriptionId") ?? "apphost-subscription");
        return Task.FromResult($$"""
          [[{"name":"Authentication__Entra__ClientId","value":"{{(drift ? "other" : "client")}}"},
            {"name":"Authentication__Entra__TenantId","value":"{{Home}}"},
            {"name":"Authentication__Entra__PublicOrigin","value":"{{(drift ? Origin : "https://new.example")}}"},
            {"name":"Authentication__Entra__ClientSecret","secretRef":"entra-secret"}]]
          """);
      }

      if (arguments[0] == "account") return Task.FromResult($"{{\"tenantId\":\"{Home}\"}}");
      if (arguments[0] == "rest") return Task.FromResult("""{"defaultUserRolePermissions":{"allowedToCreateApps":true}}""");
      if (arguments[2] == "list")
      {
        return Task.FromResult(arguments[1] == "sp" ? principal ? "[{}]" : "[]" : created ? "[" + Registration() + "]" : "[]");
      }

      if (arguments[2] == "show") return Task.FromResult(Registration());
      writes++;
      if (executable == "dotnet")
      {
        input.ShouldNotBeNull();
        if (!input.Contains("Parameters:entra-client-id", StringComparison.Ordinal))
        {
          credential = JsonNode.Parse(input)!["EntraSetup:PendingCredential"]!.ToString();
          store = $"EntraSetup:PendingClient = client\nEntraSetup:PendingCredential = {credential}";
          return Task.FromResult("");
        }

        if (interrupt) throw new InvalidOperationException("interrupted");
        Dictionary<string, string> settings = EntraUserSecrets.ParseUserSecretsList(store);
        foreach (KeyValuePair<string, JsonNode?> pair in JsonNode.Parse(input)!.AsObject())
        {
          settings[pair.Key] = pair.Value!.ToString();
        }

        settings["Azure:SubscriptionId"] = "apphost-subscription";
        settings["Azure:ResourceGroup"] = "fixture";
        store = string.Join('\n', settings.Select(pair => $"{pair.Key} = {pair.Value}"));
      }
      else if (arguments[1] == "sp")
      {
        principal = true;
      }
      else if (arguments[2] == "create")
      {
        created.ShouldBeFalse();
        created = true;
        return Task.FromResult(Registration());
      }
      else if (arguments[2] == "update")
      {
        arguments.ShouldContain(callback);
        arguments.ShouldContain("https://new.example/signin-oidc");
        callback = "https://new.example/signin-oidc";
      }
      else if (arguments[3] == "delete")
      {
        issued = false;
      }
      else if (arguments[3] == "reset")
      {
        issued.ShouldBeFalse();
        issued = true;
        return Task.FromResult($"{{\"password\":\"{Password}\"}}");
      }
      else
      {
        throw new InvalidOperationException(line);
      }

      return Task.FromResult("{}");
    }

    DeployedEntra deployedEntra = new(Capture, log.Add);
    Task Setup(bool apply, string origin = Origin) => deployedEntra.ExecuteAsync("aca-neon", Home, origin, "site", null, false, apply, false);
    await Setup(false);
    writes.ShouldBe(0);
    (await Should.ThrowAsync<InvalidOperationException>(() => Setup(true))).Message.ShouldBe("interrupted");
    interrupt = false;
    await Setup(true);
    store.ShouldContain(Password);
    writes = 0;
    await Setup(true);
    writes.ShouldBe(0);
    await Setup(true, "https://new.example");
    writes.ShouldBe(2);
    store.ShouldContain("https://new.example");
    Task Status() => deployedEntra.ExecuteAsync("aca-neon", Home, null, null, null, false, false, true);
    writes = 0;
    await Status();
    drift = true;
    await Should.ThrowAsync<InvalidOperationException>(Status);
    writes.ShouldBe(0);
    string.Join('\n', log).ShouldContain("differs: ClientId");
    string.Join('\n', log).ShouldContain("differs: PublicOrigin");
    string.Join('\n', log).ShouldNotContain(Password);
    string.Join('\n', log).ShouldNotContain("localhost");
  }

  public static async Task AuthorizedDirectoryRoleShouldAllowPlanning()
  {
    bool checkedRole = false;
    Task<string> Capture(string _, string[] arguments, string? __)
    {
      if (arguments[0] == "user-secrets") return Task.FromResult("");
      if (arguments[0] == "account") return Task.FromResult($$"""{"tenantId":"{{Home}}"}""");
      if (arguments[0] == "ad") return Task.FromResult("[]");
      if (arguments[2].EndsWith("authorizationPolicy", StringComparison.Ordinal))
        return Task.FromResult("""{"defaultUserRolePermissions":{"allowedToCreateApps":false}}""");
      arguments[2].ShouldEndWith("directoryRole?$count=true");
      arguments.ShouldContain("--headers");
      arguments.ShouldContain("ConsistencyLevel=eventual");
      checkedRole = true;
      return Task.FromResult("""{"value":[{"displayName":"Application Developer"}]}""");
    }

    DeployedEntra deployedEntra = new(Capture, _ => { });
    await deployedEntra.ExecuteAsync("aca", Home, Origin, null, null, false, false, false);
    checkedRole.ShouldBeTrue();
  }

  public static async Task RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput()
  {
    DeployedEntra.ModeError(null, false, "home", false).ShouldNotBeNull().ShouldContain("--audience");
    DeployedEntra.ModeError(null, false, null, true).ShouldNotBeNull().ShouldContain("--yes");
    DeployedEntra.ModeError("aca", true, null, false).ShouldNotBeNull().ShouldContain("--redirect-uri");
    DeployedEntra.AzureError(["ad", "app", "credential", "reset"], Password).ShouldNotContain(Password);
    string store = "";
    Task<string> Capture(string _, string[] arguments, string? __) => arguments[0] switch
    {
      "user-secrets" => Task.FromResult(store),
      "account" => Task.FromResult($$"""{"tenantId":"{{Home}}"}"""),
      _ => throw new InvalidOperationException(DeployedEntra.AzureError(arguments, "Registration missing"))
    };
    DeployedEntra deployedEntra = new(Capture, _ => { });
    Task Status() => deployedEntra.ExecuteAsync("aca", null, null, null, null, false, false, true);
    (await Should.ThrowAsync<InvalidOperationException>(Status)).Message.ShouldContain("dev entra setup --target aca");
    store = $"Parameters:entra-client-id = {Home}\nParameters:entra-public-origin = {Origin}";
    string message = (await Should.ThrowAsync<InvalidOperationException>(Status)).Message;
    message.ShouldContain("Registration missing");
    message.ShouldContain("--name");
  }

  public static async Task RenewalAndSwitchingSitesShouldKeepAllCommittedKeys()
  {
    Dictionary<string, string> settings = [];
    Dictionary<string, JsonArray> keys = new() { ["A"] = [], ["B"] = [] };
    List<string> log = [];
    string site = "A";
    Task<string> Capture(string executable, string[] arguments, string? input)
    {
      log.Add(string.Join(' ', arguments));
      if (executable == "dotnet")
      {
        if (arguments[1] == "list") return Task.FromResult(string.Join('\n', settings.Select(pair => $"{pair.Key} = {pair.Value}")));
        foreach (KeyValuePair<string, JsonNode?> pair in JsonNode.Parse(input!)!.AsObject())
          settings[pair.Key] = pair.Value!.ToString();
        return Task.FromResult("");
      }

      if (arguments[0] == "account") return Task.FromResult($$"""{"tenantId":"{{Home}}"}""");
      if (arguments[1] == "sp") return Task.FromResult("[{}]");
      string app = $$"""
        {"appId":"{{site}}","displayName":"{{site}}","signInAudience":"AzureADMultipleOrgs",
         "web":{"redirectUris":["{{Origin}}/signin-oidc"]},"passwordCredentials":{{keys[site].ToJsonString()}}}
        """;
      if (arguments[2] == "list") return Task.FromResult("[" + app + "]");
      if (arguments[2] == "show") return Task.FromResult(app);
      arguments[3].ShouldBe("reset");
      arguments.ShouldContain("--append");
      string name = arguments[Array.IndexOf(arguments, "--display-name") + 1];
      keys[site].Add(new JsonObject { ["displayName"] = name, ["keyId"] = site + keys[site].Count, ["endDateTime"] = "2099-01-01" });
      return Task.FromResult($$"""{"password":"{{Password}}{{name}}"}""");
    }

    DeployedEntra deployedEntra = new(Capture, log.Add);
    Task Apply(bool renew = false) => deployedEntra.ExecuteAsync("aca", Home, Origin, site, null, false, true, false, newSecret: renew);
    await Apply();
    string original = settings["Parameters:entra-client-secret"];
    await Apply(true);
    settings["Parameters:entra-client-secret"].ShouldNotBe(original);
    string.Join('\n', log).ShouldContain("(A0) expires 2099-01-01");
    site = "B";
    await Apply();
    site = "A";
    await Apply();
    keys["A"].Count.ShouldBe(3);
    keys["B"].Count.ShouldBe(1);
    string.Join('\n', log).ShouldNotContain(Password);
  }

  public static async Task WrongTenantAmbiguityAndNoCreatePermissionShouldRefuseBeforeWrites()
  {
    foreach (string refusal in new[] { "Install Azure CLI", "Wrong tenant", "Several registrations", "Application Developer" })
    {
      Task<string> Capture(string _, string[] arguments, string? __) => Task.FromResult(arguments[0] switch
      {
        "user-secrets" when arguments[1] == "list" => "",
        "account" => $"{{\"tenantId\":\"{Home}\"}}",
        "ad" when arguments[2] == "list" => refusal == "Several registrations" ? """[{"displayName":"site"},{"displayName":"site"}]""" : "[]",
        "rest" => """{"defaultUserRolePermissions":{"allowedToCreateApps":false},"value":[]}""",
        _ => throw new InvalidOperationException("unexpected write")
      });
      DeployedEntra deployedEntra = new(Capture, _ => { });
      string tenant = refusal == "Wrong tenant" ? Guid.NewGuid().ToString() : Home;
      (await Should.ThrowAsync<InvalidOperationException>(() =>
        deployedEntra.ExecuteAsync("aca-neon", tenant, Origin, "site", null, false, true, false, refusal != "Install Azure CLI"))).Message.ShouldContain(refusal);
    }
  }
}
