#region Purpose
// Shared output and error helpers for the agent-identity CLI commands.
#endregion

#region Design
// Machine output (--json, --raw) goes to stdout as one line and nothing else, so an agent in any
// language can capture it; progress lines are written only in the default text mode. Errors go to
// stderr and set exit code 1 in every mode. A ceremony failure prints the server's HTTP status and
// raw problem-details body from AgentIdentityRequestException.
// UsesStore: the sidecar store sits beside a key file, so a key read from stdin (or --no-store) has
// no sidecar; the agent stores what the command prints.
#endregion

namespace AgentIdentityCli.Services;

internal static class CliOutput
{
  public static bool UsesStore(string keyFilePath, bool noStore) => !noStore && !AgentKeyFile.IsStandardInput(keyFilePath);

  public static void WarnIfFileFallback(ITerminal terminal, AgentKeyLocation agentKeyLocation)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(agentKeyLocation);
    if (agentKeyLocation.UsedFileFallback)
    {
      terminal.WriteErrorLine(AgentKeyCustody.FileFallbackWarning);
    }
  }

  public static void WriteFailure(ITerminal terminal, Exception exception)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(exception);

    if (exception is AgentIdentityRequestException agentIdentityRequestException && agentIdentityRequestException.Route is not null)
    {
      string status = agentIdentityRequestException.StatusCode is null ? "unreadable response" : $"HTTP {agentIdentityRequestException.StatusCode}";
      terminal.WriteErrorLine($"POST /{agentIdentityRequestException.Route}: {status}".Red());
      terminal.WriteErrorLine(agentIdentityRequestException.ResponseBody ?? string.Empty);
    }
    else
    {
      terminal.WriteErrorLine(exception.Message.Red());
    }

    Environment.ExitCode = 1;
  }
}
