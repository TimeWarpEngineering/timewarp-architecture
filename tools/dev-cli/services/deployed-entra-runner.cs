#region Purpose
// Keep captured CLI commandOutput private, including on failed credential or user-secrets commands.
#endregion

namespace DevCli.Services;

internal static class DeployedEntraRunner
{
  internal static async Task RunAsync(ITerminal terminal, string target, string? tenant, string? origin,
    string? name, string? audience, bool sync, bool apply, bool status, CancellationToken cancellationToken)
  {
    if (!EntraCli.TryFindRepoRoot(terminal, out string root))
    {
      Environment.ExitCode = 1;
      return;
    }

    async Task<string> CaptureAsync(string executable, string[] arguments, string? input)
    {
      CommandOutput commandOutput = await Shell.Builder(executable).WithArguments(arguments).WithWorkingDirectory(root)
        .WithStandardInput(input ?? "").WithNoValidation().CaptureAsync(cancellationToken).ConfigureAwait(false);
      if (!commandOutput.Success)
      {
        throw new InvalidOperationException(executable == "az"
          ? $"Azure CLI failed during {arguments[0]}. Run az login with an authorized account and retry."
          : "Check AppHost access with dotnet user-secrets list --project " + AspireRun.AppHostProject);
      }

      return commandOutput.Stdout;
    }

    try
    {
      DeployedEntra deployedEntra = new(CaptureAsync, line => terminal.WriteLine(line));
      await deployedEntra.ExecuteAsync(target, tenant, origin, name, audience, sync, apply, status, EntraCli.AzIsOnPath()).ConfigureAwait(false);
    }
    catch (InvalidOperationException invalidOperationException)
    {
      terminal.WriteErrorLine(invalidOperationException.Message);
      Environment.ExitCode = 1;
    }
    catch (JsonException)
    {
      terminal.WriteErrorLine("Azure CLI returned invalid JSON. Check az login and retry.");
      Environment.ExitCode = 1;
    }
  }
}
