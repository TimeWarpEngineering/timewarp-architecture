#region Purpose
// Mount only the selected release in a private SDK hive. Replay the captured random inputs.
#endregion

using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

internal static partial class Sync
{
  static IEnumerable<string> Paths(string root) =>
    Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
      .Select(file => Path.GetRelativePath(root, file).Replace('\\','/'))
      .Where(path => path != Baseline).Order(StringComparer.Ordinal);

  static string Tree(string root) => Digest(string.Concat(Paths(root).Select(path =>
    path + "\0" + Hash(File.ReadAllBytes(Path.Combine(root,path))))));

  static string Generate(string scratch, string label, Dictionary<string,string> inputs, bool upgrading = false)
  {
    string version = inputs["version"];
    Require(Regex.IsMatch(version, @"\A\d+\.\d+\.\d+(-[A-Za-z0-9.-]+)?\z"), Missing);
    string package = Path.Combine(Environment.GetEnvironmentVariable("SYNC_FEED") ?? ".sync",
      $"TimeWarp.Architecture.{version}.nupkg");
    Require(File.Exists(package), $"Provide TimeWarp.Architecture.{version}.nupkg in SYNC_FEED. " + Missing);
    string work = Directory.CreateDirectory(Path.Combine(scratch, label)).FullName;
    string unpacked = Path.Combine(work, "package");
    ZipFile.ExtractToDirectory(package, unpacked);
    string[] specs = Directory.GetFiles(unpacked, "*.nuspec");
    Require(specs.Length == 1, Missing);
    XElement metadata = XDocument.Load(specs[0]).Descendants().Single(x => x.Name.LocalName == "metadata");
    Require(metadata.Element(metadata.Name.Namespace + "id")?.Value == "TimeWarp.Architecture"
      && metadata.Element(metadata.Name.Namespace + "version")?.Value == version, "Template package identity mismatch.");
    string template = Path.Combine(unpacked, "content/templates/TimeWarp.Architecture");
    string config = Path.Combine(template, ".template.config/template.json");
    JsonNode definition = JsonNode.Parse(File.ReadAllText(config))!;
    JsonObject symbols = definition["symbols"]!.AsObject();
    bool supportsTenancy = symbols.ContainsKey("tenancy");
    string[] flags = supportsTenancy ? TenantFlags : LegacyFlags;
    Require(symbols.Where(pair => (string?)pair.Value?["type"] == "parameter").Select(pair => pair.Key)
      .ToHashSet().SetEquals(flags),
      "This release needs a newer TimeWarp.Sync to handle its template parameters. See sync.md.");
    if (upgrading && supportsTenancy) inputs.TryAdd("tenancy", "false");
    Require(supportsTenancy == inputs.ContainsKey("tenancy"), Missing);
    Require((string?)symbols["ingressPort"]?["generator"] == "port", Missing);
    string[] ids = ["0e53fdd3-6f93-4d5a-9c86-040621f7929e", "a3d4de92-958f-4e04-b927-9d7605bee60e"];
    bool generatedIds = definition["guids"] != null;
    if (generatedIds)
      Require(definition["guids"]!.AsArray().Select(x => (string?)x).ToHashSet().SetEquals(ids), Missing);
    else
      Require(inputs["webId"] == ids[0] && inputs["hostId"] == ids[1], "This release used fixed UserSecretsIds. " + Missing);
    definition.AsObject().Remove("guids");
    JsonNode port = symbols["ingressPort"]!;
    port["generator"] = "constant";
    port["parameters"] = new JsonObject { ["value"] = inputs["ingress-port"] };
    File.WriteAllText(config, definition.ToJsonString());
    string output = Path.Combine(work, "output");
    Exec(work, "dotnet", "new", "install", template);
    Exec(work, "dotnet", ["new", "timewarp-architecture", "--no-update-check", "-n", inputs["name"], "-o", output,
      .. flags.SelectMany(flag => new[] { "--" + flag, inputs[flag] })]);
    HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
    foreach (string path in Paths(output))
    {
      Require(seen.Add(path), $"Ambiguous path {path}");
      if (!generatedIds) continue;
      string file = Path.Combine(output, path);
      byte[] bytes = File.ReadAllBytes(file);
      if (bytes.AsSpan().IndexOf("0e53fdd3"u8) < 0 && bytes.AsSpan().IndexOf("a3d4de92"u8) < 0) continue;
      string text = new UTF8Encoding(false, true).GetString(bytes);
      File.WriteAllText(file, text.Replace(ids[0], inputs["webId"]).Replace(ids[1], inputs["hostId"]));
    }
    string generated = Path.Combine(output, Baseline);
    if (File.Exists(generated))
    {
      string json = File.ReadAllText(generated).Replace(ids[0], inputs["webId"]).Replace(ids[1], inputs["hostId"]);
      File.WriteAllText(generated, json);
      Dictionary<string,string> actual = Inputs(generated);
      Require(inputs.Count == actual.Count && inputs.All(pair => string.Equals(pair.Value, actual[pair.Key], StringComparison.OrdinalIgnoreCase)), Missing);
      File.Delete(generated);
    }
    return output;
  }
}
