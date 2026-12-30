#region Purpose
// `dev entra setup`: configure local Web.Server or plan and apply deployed AppHost sign-in, including secret renewal.
#endregion

#region Design
// Thin Nuru shell: declares the route and options, then hands EntraSetupOptions to
// EntraSetupRunner (services/entra-setup-runner.cs), which owns the non-interactive flow,
// idempotency, secret-mint rules, and dry-run behavior.
#endregion

namespace DevCli.Commands;

[NuruRoute("setup", Description = "Configure local or deployed Microsoft 365 sign-in")]
[NuruRouteExample("entra setup --target aca --public-origin https://site.example --new-secret", Description = "Plan deployed credential renewal")]
[NuruRouteExample("entra setup", Description = "Create or reuse TimeWarp Architecture Dev and write user secrets")]
[NuruRouteExample("entra setup --dry-run", Description = "Print az and user-secrets invocations without running them")]
[NuruRouteExample("entra setup --tenant contoso.com", Description = "Select the tenant by default domain when more than one is visible")]
[NuruRouteExample("entra setup --public-origin https://arch.timewarp.work --new-secret")]
internal sealed class EntraSetupCommand : EntraGroup, ICommand<Unit>
{
  [Option("name", Description = "App registration display name (default: TimeWarp Architecture Dev, suffixed with tenant domain when known)")]
  public string? Name { get; set; }

  [Option("tenant", Description = "Tenant id, default domain, or display name (required when more than one tenant is visible)")]
  public string? Tenant { get; set; }

  [Option("public-origin", Description = "Public HTTPS origin; adds {origin}/signin-oidc to redirect URIs and user secrets")]
  public string? PublicOrigin { get; set; }

  [Option("redirect-uri", Description = "Additional redirect URI (repeatable)")]
  public string[] RedirectUri { get; set; } = [];

  [Option("new-secret", Description = "Rotate the client secret on the same app (tenant/app changes re-mint without this flag)")]
  public bool NewSecret { get; set; }

  [Option("dry-run", Description = "Print az and user-secrets invocations without running them")]
  public bool DryRun { get; set; }

  [Option("target", Description = "ACA deployment target (aca or aca-neon)")]
  public string? Target { get; set; }

  [Option("audience", Description = "home or any organization")]
  public string? Audience { get; set; }

  [Option("sync", Description = "Request directory sync permission")]
  public bool Sync { get; set; }

  [Option("yes", Description = "Apply the deployed plan")]
  public bool Yes { get; set; }

  internal sealed class Handler : IRequestHandler<EntraSetupCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(EntraSetupCommand command, CancellationToken ct)
    {
      if (!AppFeatures.Require(Terminal, "dev entra setup", AppFeatures.WebAppFeature)) return Unit.Value;
      if (DeployedEntra.ModeError(command.Target, command.RedirectUri.Length > 0, command.Audience, command.Yes) is { } error)
      {
        Terminal.WriteErrorLine(error);
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (command.Target is not null)
      {
        await DeployedEntraRunner.RunAsync(Terminal, command.Target, command.Tenant,
          command.PublicOrigin, command.Name, command.Audience, command.Sync, command.Yes && !command.DryRun, false, ct, command.NewSecret).ConfigureAwait(false);
        return Unit.Value;
      }

      EntraSetupOptions entraSetupOptions = new(
        command.Name,
        command.Tenant,
        command.PublicOrigin,
        command.RedirectUri,
        command.NewSecret,
        command.DryRun,
        command.Sync);
      await EntraSetupRunner.RunAsync(Terminal, entraSetupOptions, ct).ConfigureAwait(false);
      return Unit.Value;
    }
  }
}
