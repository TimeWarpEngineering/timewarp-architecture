#region Purpose
// Reads and writes the agent's PEM key at the path the agent names, and loads it as an AgentKeyPair.
#endregion

#region Design
// Custody is the agent's. This CLI reads the key from the path the agent passes (--key-file), or
// from standard input when that path is "-", so a key kept in a secret manager never has to be
// written to disk for this tool. Standard input arrives through a line reader the command passes
// (ITerminal.ReadLine), because this CLI bans Console and the test project links this file without
// TimeWarp.Terminal. Write exists only for keygen and demo, at the path the caller
// chose; it restricts the file to the owner where the platform allows and treats a chmod failure
// as best-effort.
// Parsing, the P-256 check, key id, and signing are AgentKeyPair (TimeWarp.Identity); this file
// adds only the file and stdin access a library must not own.
#endregion

namespace AgentIdentityCli.Services;

internal static class AgentKeyFile
{
  public const string StandardInputPath = "-";

  public static bool IsStandardInput(string keyFilePath) =>
    string.Equals(keyFilePath, StandardInputPath, StringComparison.Ordinal);

  public static AgentKeyPair Load(string keyFilePath, Func<string?> readStandardInputLine)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(keyFilePath);
    ArgumentNullException.ThrowIfNull(readStandardInputLine);

    if (IsStandardInput(keyFilePath))
    {
      return AgentKeyPair.FromPem(ReadAll(readStandardInputLine));
    }

    if (!File.Exists(keyFilePath))
    {
      throw new FileNotFoundException($"Key file not found: {keyFilePath}", keyFilePath);
    }

    return AgentKeyPair.FromPem(File.ReadAllText(keyFilePath));
  }

  private static string ReadAll(Func<string?> readStandardInputLine)
  {
    var stringBuilder = new StringBuilder();
    for (string? line = readStandardInputLine(); line is not null; line = readStandardInputLine())
    {
      stringBuilder.AppendLine(line);
    }

    return stringBuilder.ToString();
  }

  public static void Write(string keyFilePath, string pem, bool force)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(keyFilePath);
    ArgumentException.ThrowIfNullOrWhiteSpace(pem);

    if (IsStandardInput(keyFilePath))
    {
      throw new InvalidOperationException("Name a key file path to write; \"-\" is read-only standard input.");
    }

    if (File.Exists(keyFilePath) && !force)
    {
      throw new InvalidOperationException($"Key file already exists: {keyFilePath}. Pass --force to overwrite.");
    }

    string? directory = Path.GetDirectoryName(Path.GetFullPath(keyFilePath));
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

    File.WriteAllText(keyFilePath, pem);
    if (!OperatingSystem.IsWindows())
    {
      try
      {
        File.SetUnixFileMode(keyFilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
      }
      catch (Exception exception)
      {
        _ = exception;
      }
    }
  }
}
