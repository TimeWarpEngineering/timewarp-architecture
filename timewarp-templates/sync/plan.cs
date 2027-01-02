#region Purpose
// Git detects renames on pristine trees. Merge local bytes in memory, keeping the real index untouched.
#endregion

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static partial class Sync
{
  static string Snapshot()
  {
    string status = Git("status", "--porcelain=v1", "-z", "--untracked-files=all");
    string changes = Git("ls-files", "-z", "--modified", "--others", "--exclude-standard");
    return Digest(Git("rev-parse", "HEAD") + Git("ls-files", "-s", "-z") + status +
      string.Concat(changes.Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(path => path + "\0" + Hash(Read(path)))) +
      Hash(Read(Baseline)) + Hash(Read(Keeps)));
  }

  static bool Protected(string path, byte[]? content)
  {
    if (Regex.IsMatch(path,
      @"(?i)(^|/)(data|app_data|deploy|infra|\.github|kanban/upstream|migrations?|\.sync/(keep|baseline)|\.env(rc)?|appsettings|launchsettings|secrets?|[^/]*modelSnapshot)(/|\.|$)|\.(jsonc?|ya?ml|config|pem|pfx|key|db|sqlite\d*|sql|bicep|tf|env|toml)$"))
      return true;
    if (content == null || content.Contains((byte)0)) return false;
    string text = Encoding.UTF8.GetString(content);
    const string sensitive = @"(?:tenant[-_]?id|subscription[-_]?id|client[-_]?id|deployment[-_]?id|ingress-port|password|secret|token|connectionstring|api_?key)";
    return Regex.IsMatch(text, @"(?i)<UserSecretsId>\s*[^<\s]|BEGIN [^\r\n]*PRIVATE KEY")
      || Regex.IsMatch(text, "(?i)" + sensitive + """\s*["']?\s*[:=]\s*[$@]*(?:["]{3,}|["'])[^"'\r\n]""")
      || Regex.IsMatch(text, @"(?im)^\s*(?:export\s+)?[\w-]*" + sensitive + @"\s*=\s*[^\s""';]+", RegexOptions.NonBacktracking)
        && !Regex.IsMatch(path, @"(?i)\.(cs|razor|cshtml|js|ts|fs|vb)$");
  }

  static void Write(string path, byte[]? bytes)
  {
    Validate(path);
    if (bytes == null) { File.Delete(path); return; }
    string folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
    Directory.CreateDirectory(folder);
    string temporary = Path.Combine(folder, Path.GetRandomFileName());
    try
    {
      File.WriteAllBytes(temporary, bytes);
      if (!OperatingSystem.IsWindows() && File.Exists(path)) File.SetUnixFileMode(temporary, File.GetUnixFileMode(path));
      File.Move(temporary, path, overwrite: true);
    }
    finally { File.Delete(temporary); }
  }

  static void WriteBaseline(Dictionary<string,string> inputs)
  {
    Require(!File.Exists(Baseline) || Clean(Baseline), "Commit the current baseline first.");
    Write(Baseline, JsonSerializer.SerializeToUtf8Bytes(inputs, new JsonSerializerOptions { WriteIndented = true }));
  }

  static bool Clean(string path) => Git("status", "--porcelain", "--ignored", "--", path).Length == 0;

  static void Plan(string original, string target, string snapshot, Dictionary<string,string> inputs, string[] args)
  {
    string[] diff = Git("diff", "--no-index", "--no-ext-diff", "--name-status", "-z", "-M", original, target).Split('\0');
    HashSet<string> keep = File.Exists(Keeps) ? File.ReadAllLines(Keeps).ToHashSet() : [];
    foreach (string path in keep) Validate(path);
    Dictionary<string,byte[]?> before = new();
    Dictionary<string,byte[]?> after = new();
    bool blocked = false;
    bool verify = args[0] == "verify";
    string[] removed = Paths(original).Except(Paths(target)).ToArray();
    string[] added = Paths(target).Except(Paths(original)).ToArray();
    for (int i = 0; i < diff.Length - 1;)
    {
      string operation = diff[i++];
      bool rename = operation.StartsWith('R');
      string path = Path.GetRelativePath(operation == "A" ? target : original, diff[i++]).Replace('\\','/');
      string destination = rename ? Path.GetRelativePath(target, diff[i++]).Replace('\\','/') : path;
      string description = rename ? $"rename {path} -> {destination}" : $"{operation} {path}";
      byte[]? ours = before[path] = Read(path);
      byte[]? existing = before[destination] = Read(destination);
      string baseFile = Path.Combine(original, path);
      string nextFile = Path.Combine(target, destination);
      byte[]? prior = operation == "A" ? null : File.ReadAllBytes(baseFile);
      byte[]? next = operation == "D" ? null : File.ReadAllBytes(nextFile);
      if (verify) continue;
      if (keep.Contains(path) || keep.Contains(destination))
      {
        Console.WriteLine($"kept {description}");
        continue;
      }
      if ((!rename || ours == null) && Hash(existing) == Hash(next))
      {
        Console.WriteLine($"already {description}");
        continue;
      }
      if (Protected(path, ours) || Protected(path, prior) || Protected(destination, next))
      {
        Console.WriteLine($"protected decision {description}");
        blocked = true;
        continue;
      }
      try
      {
        if (rename)
        {
          if (removed.Count(x => Hash(File.ReadAllBytes(Path.Combine(original,x))) == Hash(prior)) > 1 ||
              added.Count(x => Hash(File.ReadAllBytes(Path.Combine(target,x))) == Hash(next)) > 1)
            throw new MergeConflict();
          if (existing != null || ours == null) throw new MergeConflict();
          after[path] = null;
        }
        byte[]? result = next;
        if (Hash(ours) != Hash(prior))
        {
          if (ours == null || prior == null || next == null) throw new MergeConflict();
          result = Hash(prior) == Hash(next) ? ours : Exec(".", "git", "merge-file", "-p", "--", path, baseFile, nextFile);
        }
        if (Hash(result) != Hash(existing)) after[destination] = result;
        Console.WriteLine(description);
      }
      catch (MergeConflict)
      {
        blocked = true;
        Console.WriteLine($"conflict {description}");
      }
    }

    string identity = Tree(original) + Tree(target) + JsonSerializer.Serialize(inputs) + Hash(Read(Keeps)) + Hash(Read(Baseline));
    string State() => Digest(identity + string.Concat(before.Keys.Order(StringComparer.Ordinal).Select(x => x + "\0" + Hash(Read(x)))));
    string state = State();
    if (verify)
    {
      Require(args[2] == state && before.Keys.All(Clean) && Clean(Keeps) && snapshot == Snapshot(),
        "Result differs or is uncommitted. Review and commit the applied paths before verification.");
      WriteBaseline(inputs);
      Console.WriteLine("Verified. Commit the baseline separately. Ledger unchanged.");
      return;
    }
    foreach (string path in after.Keys.Where(path => !Clean(path)))
    {
      Console.WriteLine($"dirty decision {path}");
      blocked = true;
    }
    Require(!blocked, "Resolve decisions and preview again. See .sync/keep in sync.md.");
    string preview = Digest(snapshot + state);
    Console.WriteLine("preview " + preview);
    if (args[0] != "apply") return;
    Require(args[2] == preview && snapshot == Snapshot() && state == State(), "Stale preview. Run diff again.");
    string resultToken = Digest(identity + string.Concat(before.Keys.Order(StringComparer.Ordinal)
      .Select(x => x + "\0" + Hash(after.GetValueOrDefault(x, before[x])))));
    Console.WriteLine("expected result " + resultToken);
    foreach ((string path, byte[]? bytes) in after.OrderBy(pair => pair.Value == null))
    {
      Require(Hash(Read(path)) == Hash(before[path]) && Clean(path), $"Concurrent change at {path}. Review partial apply.");
      Write(path, bytes);
    }
    Require(State() == resultToken, "Concurrent change. Review partial apply.");
    Console.WriteLine("result " + resultToken);
  }
}
