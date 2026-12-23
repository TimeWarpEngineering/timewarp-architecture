#region Purpose
// Scaffold the resolved app's first migration without connecting to a database.
#endregion

#region Design
// Any existing migration source belongs to the app. Fail closed on partial output so a
// failed scaffold cannot silently become the base for a second initial migration.
#endregion

namespace DevCli.Commands;

[NuruRoute("init", Description = "Create the first PostgreSQL migration if the app has no history")]
internal sealed class DbInitCommand : DbGroup, ICommand<Unit>
{
  internal sealed class Handler(ITerminal terminal) : IRequestHandler<DbInitCommand, Unit>
  {
    public async ValueTask<Unit> Handle(DbInitCommand command, CancellationToken ct)
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        terminal.WriteErrorLine("Initialize the app's Git repository first.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string directory = Path.Combine(root, DbEf.MigrationsDirectory);
      if (Directory.Exists(directory) && Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories).Any())
      {
        if (!File.Exists(Path.Combine(directory, DbEf.SnapshotFileName))
          || !Directory.EnumerateFiles(directory, "*.cs").Any(path =>
            !path.EndsWith(".Designer.cs", StringComparison.Ordinal) && Path.GetFileName(path) != DbEf.SnapshotFileName))
        {
          terminal.WriteErrorLine($"Incomplete migration history in {directory}. Restore the missing files before continuing.");
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        terminal.WriteLine("Keeping existing PostgreSQL migrations.");
        return Unit.Value;
      }

      int exitCode = await DotNet.Restore()
        .WithProject(DbEf.StartupProject)
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .RunAsync(ct).ConfigureAwait(false);
      if (exitCode != 0)
      {
        Environment.ExitCode = exitCode;
        return Unit.Value;
      }

      return await new DbAddMigrationCommand.Handler(terminal)
        .Handle(new DbAddMigrationCommand { Name = "Initial" }, ct).ConfigureAwait(false);
    }
  }
}
