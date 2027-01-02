#region Purpose
// Dispatch offline upgrades. Never echo child output or local file contents on failure.
#endregion

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args.Length < 2)
{
  Console.Error.WriteLine("dev sync status | diff VERSION | apply VERSION PREVIEW | verify VERSION RESULT | rebaseline INPUT.json [PREVIEW] | port TASK INSTANCE-TASK-PATH CHANGED-PATH");
  return 1;
}
Directory.SetCurrentDirectory(args[0]);
try
{
  Sync.Run(args[1..]);
  return 0;
}
catch (InvalidOperationException error)
{
  Console.Error.WriteLine(error.Message);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or FormatException or InvalidDataException or System.Xml.XmlException)
{
  Console.Error.WriteLine("Unreadable artifact, metadata or checkout. Check sync.md and re-preview before retrying.");
}
return 1;

internal static partial class Sync
{
  const string Baseline = ".sync/baseline.json";
  const string Keeps = ".sync/keep";
  const string Ledger = "kanban/upstream/timewarp-architecture.md";
  const string Missing = "Need an exact template version, generation name, all release flags, both original UserSecretsIds and ingress port. Review sync.md and run rebaseline INPUT.json.";
  static readonly string[] LegacyFlags = ["api", "grpc", "web", "postgres", "yarp"];
  static readonly string[] TenantFlags = [.. LegacyFlags, "tenancy"];
  static string Hash(byte[]? bytes) => bytes == null ? "-" : Convert.ToHexString(SHA256.HashData(bytes));
  static string Digest(string text) => Hash(Encoding.UTF8.GetBytes(text));
  static void Require(bool ok, string message)
  {
    if (!ok) throw new InvalidOperationException(message);
  }

  static byte[] Exec(string directory, string command, params string[] arguments)
  {
    ProcessStartInfo info = new(command)
    {
      WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true,
      UseShellExecute = false
    };
    foreach (string value in arguments) info.ArgumentList.Add(value);
    info.Environment["GIT_OPTIONAL_LOCKS"] = "0";
    info.Environment["GIT_LITERAL_PATHSPECS"] = "1";
    if (command == "dotnet")
    {
      info.Environment["DOTNET_CLI_HOME"] = directory;
      info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
      info.Environment["DOTNET_NOLOGO"] = "1";
    }
    using Process process = Process.Start(info)!;
    Task stderr = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
    using MemoryStream bytes = new();
    process.StandardOutput.BaseStream.CopyTo(bytes);
    process.WaitForExit();
    stderr.GetAwaiter().GetResult();
    if (arguments[0] == "merge-file" && process.ExitCode != 0) throw new MergeConflict();
    Require(process.ExitCode == 0 || (process.ExitCode == 1 && arguments.Contains("--no-index")),
      $"{command} {arguments[0]} failed. Check Git root, .NET SDK, package identity and generation inputs.");
    return bytes.ToArray();
  }
  sealed class MergeConflict : Exception;
  static string Git(params string[] arguments) => Encoding.UTF8.GetString(Exec(".", "git", arguments)).TrimEnd('\n', '\r');

  static void Validate(string path)
  {
    Require(!Path.IsPathRooted(path) && !path.Contains('\\') && !path.Any(char.IsControl), "Unsafe path.");
    string current = ".";
    foreach (string piece in path.Split('/'))
    {
      Require(piece is not ("" or "." or "..") && !piece.Equals(".git", StringComparison.OrdinalIgnoreCase)
        && !piece.Contains(':') && piece == piece.TrimEnd(' ', '.'), "Unsafe path component.");
      current = Path.Combine(current, piece);
      Require(new FileInfo(current).LinkTarget == null && new DirectoryInfo(current).LinkTarget == null, "Symlink collision. Resolve before sync.");
    }
    Require(!Directory.Exists(path), $"Directory collision at {path}");
  }

  static byte[]? Read(string path)
  {
    Validate(path);
    return File.Exists(path) ? File.ReadAllBytes(path) : null;
  }

  static Dictionary<string,string> Inputs(string path)
  {
    Require(File.Exists(path), Missing);
    using JsonDocument doc = JsonDocument.Parse(File.ReadAllBytes(path));
    Require(doc.RootElement.ValueKind == JsonValueKind.Object, Missing);
    Dictionary<string,string> values = new();
    foreach (JsonProperty property in doc.RootElement.EnumerateObject())
      Require(property.Value.ValueKind == JsonValueKind.String && values.TryAdd(property.Name, property.Value.GetString()!), Missing);
    string[] flags = values.ContainsKey("tenancy") ? TenantFlags : LegacyFlags;
    string[] keys = ["version", "name", "webId", "hostId", "ingress-port", .. flags];
    Require(values.Keys.All(keys.Contains), "Unknown generation inputs. Check the schema or upgrade TimeWarp.Sync as described in sync.md.");
    Require(keys.All(values.ContainsKey)
      && Regex.IsMatch(values["name"], @"\A[A-Za-z_][A-Za-z0-9_.-]*\z")
      && Guid.TryParseExact(values["webId"], "D", out Guid web)
      && Guid.TryParseExact(values["hostId"], "D", out Guid host) && web != host
      && int.TryParse(values["ingress-port"], out int port) && port is > 0 and <= 65535
      && flags.All(flag => bool.TryParse(values[flag], out _)), Missing);
    return values;
  }

  static void RunCore(string[] args, string scratch)
  {
    Require(Git("rev-parse", "--show-toplevel").Replace('\\','/') == Environment.CurrentDirectory.Replace('\\','/'), "Run from the Git root.");
    Validate(Baseline);
    Validate(Keeps);
    Validate(Ledger);
    if (args is ["port", var task, var card, var file])
    {
      Port(task, card, file);
      return;
    }
    if (File.Exists(Ledger))
      foreach (LedgerRow row in ReadTable(File.ReadAllLines(Ledger).ToList()).Rows)
        if (row.Deferred && row.Id.Length > 0) Console.WriteLine("deferred upstream " + row.Id);
    Console.WriteLine("Unlisted upstream tasks remain unverified.");
    bool reset = args is ["rebaseline", _] or ["rebaseline", _, _];
    bool status = args is ["status"];
    Require(reset || status || args is ["diff", _] or ["apply" or "verify", _, _], "See sync.md for commands. Supply an explicit version.");
    Dictionary<string,string> inputs = Inputs(reset ? args[1] : Baseline);
    Console.WriteLine($"Baseline {inputs["version"]} for {inputs["name"]}");
    string original = Generate(scratch, "original", inputs);
    string snapshot = Snapshot();
    if (reset)
    {
      foreach (string path in Paths(original))
        if (Hash(Read(path)) != Hash(File.ReadAllBytes(Path.Combine(original,path)))) Console.WriteLine($"deviation {path}");
      string token = Digest(snapshot + JsonSerializer.Serialize(inputs) + Tree(original));
      Console.WriteLine("preview " + token);
      if (args.Length == 3)
      {
        Require(token == args[2] && snapshot == Snapshot(), "Stale rebaseline.");
        WriteBaseline(inputs);
      }
      return;
    }
    if (status)
    {
      foreach (string path in Paths(original))
        if (Hash(Read(path)) != Hash(File.ReadAllBytes(Path.Combine(original,path)))) Console.WriteLine($"local {path}");
      if (File.Exists(Keeps)) foreach (string path in File.ReadLines(Keeps)) { Validate(path); Console.WriteLine($"keep {path}"); }
      return;
    }
    inputs["version"] = args[1];
    string target = Generate(scratch, "target", inputs, upgrading: true);
    Plan(original, target, snapshot, inputs, args);
  }

  internal static void Run(string[] args)
  {
    DirectoryInfo scratch = Directory.CreateTempSubdirectory("architecture-sync-");
    try { RunCore(args, scratch.FullName); }
    finally { scratch.Delete(true); }
  }
}
