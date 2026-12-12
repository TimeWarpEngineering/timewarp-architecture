#region Purpose
// Pins the dev-run host chat-target check: environment or `Key = Value` user-secrets lines, never the value.
#endregion

#region Design
// SetupCommand_Should_AppearInTheContractsSource: The id in the command must be the one web-server actually uses.
#endregion

namespace AiPreflight_;

internal class HasKey_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<HasKey_Given_>();

  public static Task EnvironmentValue_Should_Count()
  {
    AiPreflight.HasKey("present", secretsList: null).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task BlankEnvironment_And_SpacedSecretsLine_Should_Count()
  {
    AiPreflight.HasKey("  ", "Other = 1\nAI:ApiKey = secret-value\n").ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task SecretsLine_Without_Spaces_Around_Equals_Should_Not_Count()
  {
    AiPreflight.HasKey(null, "AI:ApiKey=secret-value").ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task BlankSecretValue_Should_Not_Count()
  {
    AiPreflight.HasKey(null, "AI:ApiKey =   ").ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task MissingKey_Should_Not_Count()
  {
    AiPreflight.HasKey(null, "Azure:SubscriptionId = abc").ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class WarningLead_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WarningLead_Given_>();

  public static Task Leads_Should_NameTheCommand_And_NotASecret()
  {
    string readable = AiPreflight.WarningLead(secretsListSucceeded: true);
    string unreadable = AiPreflight.WarningLead(secretsListSucceeded: false);
    readable.ShouldContain("AI:Endpoint");
    readable.ShouldContain("AI:Model");
    readable.ShouldContain("AI:ApiKey");
    unreadable.ShouldContain("host chat target");
    readable.ShouldNotContain("secret-value");
    unreadable.ShouldNotContain("secret-value");
    AiPreflight.SetupCommand.ShouldBe(
      "dotnet user-secrets set \"AI:Endpoint\" \"https://api.x.ai/v1\" --id " + AiPreflight.UserSecretsId
      + "\n"
      + "dotnet user-secrets set \"AI:Model\" \"grok-4.7\" --id " + AiPreflight.UserSecretsId
      + "\n"
      + "dotnet user-secrets set \"AI:ApiKey\" \"<your-api-key>\" --id " + AiPreflight.UserSecretsId);
    AiPreflight.SetupCommand.ShouldNotContain("--project");
    AiPreflight.IsComplete(
      "https://api.x.ai/v1",
      "grok-4.7",
      "present",
      secretsList: null).ShouldBeTrue();
    AiPreflight.MissingNames(null, "grok-4.7", "present", secretsList: null).ShouldBe([AiPreflight.EndpointName]);
    AiPreflight.WarningLead(secretsListSucceeded: true, [AiPreflight.EndpointName])
      .ShouldContain(AiPreflight.EndpointName);
    return Task.CompletedTask;
  }

  public static Task SetupCommand_Should_AppearInTheContractsSource()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    string contracts = File.ReadAllText(Path.Combine(
      directory,
      "source",
      "container-apps",
      "web",
      "features",
      "agent-chat",
      "ai-chat-contracts.cs"));
    contracts.ShouldContain(AiPreflight.WebServerProject);
    contracts.ShouldContain("<your-api-key>");
    contracts.ShouldContain("AI:Endpoint");
    contracts.ShouldContain("AI:Model");
    contracts.ShouldContain("AI:ApiKey");
    contracts.ShouldContain("AI__Endpoint");
    contracts.ShouldContain("AI__Model");
    contracts.ShouldContain($"UserSecretsId = \"{AiPreflight.UserSecretsId}\"");
    contracts.ShouldContain("--id \" + UserSecretsId");

    string project = File.ReadAllText(Path.Combine(directory, AiPreflight.WebServerProject));
    project.ShouldContain($"<UserSecretsId>{AiPreflight.UserSecretsId}</UserSecretsId>");
    return Task.CompletedTask;
  }
}
