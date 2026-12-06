#region Purpose
// `dev entra disable`: unwire Microsoft 365 sign-in locally by clearing the Entra client id and secret from Web.Server user secrets.
#endregion

#region Design
// Local only, no Azure change. Idempotent. Microsoft 365 is wired exactly when
// Authentication:Entra:ClientId is non-empty, so removing ClientId and ClientSecret unwires it.
// The tenant keys stay. The app registration stays in Azure; `dev entra setup` without
// --new-secret wires it again and mints a credential because the stored secret is gone.
// dotnet user-secrets remove fails when the key is absent, so remove runs only for keys the list shows.
#endregion

namespace DevCli.Commands;

[NuruRoute("disable", Description = "Remove Authentication:Entra:ClientId and ClientSecret from Web.Server user secrets so Microsoft 365 is not wired (no Azure change)")]
internal sealed class EntraDisableCommand : EntraGroup, ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<EntraDisableCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private EntraCli EntraCli = null!;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(EntraDisableCommand command, CancellationToken ct)
    {
      if (!AppFeatures.Require(Terminal, "dev entra disable", AppFeatures.WebAppFeature)) return Unit.Value;

      if (!EntraCli.TryFindRepoRoot(Terminal, out string repoRoot))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      EntraCli = new EntraCli(Terminal, repoRoot, dryRun: false, ct);
      CommandOutput listedCommandOutput = await EntraCli.ListUserSecretsAsync().ConfigureAwait(false);
      if (!listedCommandOutput.Success)
      {
        EntraCli.WriteFailure(listedCommandOutput, "Failed to list Web.Server user secrets.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Dictionary<string, string> secrets = EntraUserSecrets.ParseUserSecretsList(listedCommandOutput.Stdout);
      int removed = 0;
      foreach (string key in new[] { EntraSetup.ClientIdKey, EntraSetup.ClientSecretKey })
      {
        if (!secrets.ContainsKey(key))
        {
          continue;
        }

        CommandOutput removedCommandOutput = await EntraCli.RemoveUserSecretAsync(key).ConfigureAwait(false);
        if (!removedCommandOutput.Success)
        {
          EntraCli.WriteFailure(removedCommandOutput, $"Failed to remove {key}.");
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        removed++;
      }

      if (removed == 0)
      {
        Terminal.WriteLine("Authentication:Entra:ClientId and ClientSecret are not set in user secrets; Microsoft 365 is not wired.".Green());
      }
      else
      {
        Terminal.WriteLine("Authentication:Entra:ClientId and ClientSecret were removed from user secrets; Microsoft 365 is not wired.".Green());
      }

      Terminal.WriteLine("Azure app registration was not changed. Wire Microsoft 365 again with `dev entra setup`.");
      return Unit.Value;
    }
  }
}
