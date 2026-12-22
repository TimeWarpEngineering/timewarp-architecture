#region Purpose
// Generates the feature filename grammar outputs (analyzer .g.cs and one .g.props per family) from
// feature-filename-grammar.json.
#endregion

#region Design
// feature-filename-grammar.json is the registry (routed layers, unrouted layers, function→layer
// map). It is family-agnostic. This generator writes four checked-in files from it:
//   - the convention analyzers' feature-filename-grammar.g.cs (TWA0015/TWA0016 constants, plus the
//     Families constant the analyzer derives its per-family path markers from), once;
//   - source/container-apps/{family}/msbuild/feature-filename-grammar.g.props, once per family in
//     Families. Each carries the layer-suffix regex, layer and function items, and the hybrid
//     Compile globs for {Prefix}FeatureTreeRoot and {Prefix}PlatformTreeRoot.
// `dev regenerate-generated` runs it, and `dev workflow` fails on any diff afterwards. The build
// does not run it: a build that rewrites tracked files from checkout timestamps broke a runner
// that had no generator toolchain (task 519).
//
// Families is the one authored family list. Should_Keep_Grammar_Registry_In_Sync
// (tests/analyzers/timewarp-architecture-analyzers-tests) keeps its own copy and checks it against
// the .g.cs Families constant. yarp is a single-project family with no concern trees and is left out.
//
// Unrouted layers (for example "tests") are accepted by the regex and the analyzer's Layers set like
// a routed layer, get a layer item with no Project metadata, and get no Compile ItemGroup, so a
// co-located `-tests.cs` runfile is validated by the grammar and compiles into no layer project.
// Functions may map only to routed layers. A layer suffix that ends with another layer suffix is
// refused, because one file would match two layer globs.
//
// Shared layers (task 584, "sharedLayers": { "model": [ "domain", "infrastructure" ] }) are the
// include-list form: one suffix with no project of its own that compiles into each listed routed
// layer's project. The suffix joins the regex, the analyzer's Layers set and the layer items (with
// a Projects list), and its globs go inside each target layer's Compile ItemGroup, so no
// {family}-model project condition is ever emitted. A target must be a routed layer, the include
// list is non-empty with no duplicate, and the name may not also be a routed or unrouted layer.
// Functions may not map to a shared layer: a function names one layer, and a shared suffix is several.
//
// Output is LF with no BOM so the files do not change with the OS. Ordering: Layers keeps JSON
// order (routed, then unrouted not already routed, then shared); a layer's Compile group lists its
// own globs, then each shared suffix that targets it in JSON order; function items sort by name (ordinal);
// FunctionsLongestFirst and the regex alternation sort by length descending, then ordinal.
#endregion

namespace DevCli.Services;

internal sealed record FeatureFilenameGrammarRegistry(
  IReadOnlyList<string> Layers,
  IReadOnlyList<string> UnroutedLayers,
  IReadOnlyList<KeyValuePair<string, string>> Functions)
{
  internal IReadOnlyList<KeyValuePair<string, IReadOnlyList<string>>> SharedLayers { get; init; } = [];

  internal IReadOnlyList<string> AllLayers =>
  [
    .. Layers,
    .. UnroutedLayers.Where(layer => !Layers.Contains(layer, StringComparer.Ordinal)),
    .. SharedLayers.Select(sharedKeyValuePair => sharedKeyValuePair.Key),
  ];

  internal IEnumerable<string> SharedLayersInto(string layer) =>
    SharedLayers
      .Where(sharedKeyValuePair => sharedKeyValuePair.Value.Contains(layer, StringComparer.Ordinal))
      .Select(sharedKeyValuePair => sharedKeyValuePair.Key);
}

internal sealed record FeatureFilenameGrammarOutput(string RelativePath, string Text);

internal static class FeatureFilenameGrammarGenerator
{
  internal const string JsonRelativePath =
    "source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.json";

  internal const string CsRelativePath =
    "source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.g.cs";

  internal static readonly (string Prefix, string Family)[] Families =
  [
    ("Web", "web"),
    ("Api", "api"),
    ("Grpc", "grpc"),
  ];

  internal static string PropsRelativePath(string family) =>
    $"source/container-apps/{family}/msbuild/feature-filename-grammar.g.props";

  internal static IReadOnlyList<string> OutputRelativePaths =>
    [CsRelativePath, .. Families.Select(family => PropsRelativePath(family.Family))];

  internal static bool TryParse(string json, out FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry, out string error)
  {
    featureFilenameGrammarRegistry = new FeatureFilenameGrammarRegistry([], [], []);
    error = string.Empty;

    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      JsonElement root = jsonDocument.RootElement;

      if (root.ValueKind != JsonValueKind.Object)
      {
        error = "feature-filename-grammar.json must be a JSON object.";
        return false;
      }

      if (!TryReadStrings(root, "layers", required: true, out string[] layers, ref error)) return false;
      if (!TryReadStrings(root, "unroutedLayers", required: false, out string[] unrouted, ref error)) return false;
      if (!TryReadSharedLayers(root, out List<KeyValuePair<string, IReadOnlyList<string>>> shared, ref error)) return false;

      if (!root.TryGetProperty("functions", out JsonElement functionsElement)
        || functionsElement.ValueKind != JsonValueKind.Object)
      {
        error = "feature-filename-grammar.json needs a \"functions\" object.";
        return false;
      }

      List<KeyValuePair<string, string>> functions = [];
      foreach (JsonProperty jsonProperty in functionsElement.EnumerateObject())
      {
        if (jsonProperty.Value.ValueKind != JsonValueKind.String)
        {
          error = $"Function '{jsonProperty.Name}' must map to a layer name string.";
          return false;
        }

        functions.Add(new KeyValuePair<string, string>(jsonProperty.Name, jsonProperty.Value.GetString()!));
      }

      featureFilenameGrammarRegistry = new FeatureFilenameGrammarRegistry(layers, unrouted, functions)
      {
        SharedLayers = shared,
      };
      return true;
    }
    catch (JsonException jsonException)
    {
      error = $"feature-filename-grammar.json is not valid JSON: {jsonException.Message}";
      return false;
    }
  }

  internal static string? Validate(FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry)
  {
    foreach (KeyValuePair<string, string> functionKeyValuePair in featureFilenameGrammarRegistry.Functions)
    {
      if (!featureFilenameGrammarRegistry.Layers.Contains(functionKeyValuePair.Value, StringComparer.Ordinal))
      {
        return $"Function '{functionKeyValuePair.Key}' maps to unregistered layer '{functionKeyValuePair.Value}'.";
      }
    }

    foreach (KeyValuePair<string, IReadOnlyList<string>> sharedKeyValuePair in featureFilenameGrammarRegistry.SharedLayers)
    {
      if (featureFilenameGrammarRegistry.Layers.Contains(sharedKeyValuePair.Key, StringComparer.Ordinal)
        || featureFilenameGrammarRegistry.UnroutedLayers.Contains(sharedKeyValuePair.Key, StringComparer.Ordinal))
      {
        return $"Shared layer '{sharedKeyValuePair.Key}' is also a routed or unrouted layer.";
      }

      if (sharedKeyValuePair.Value.Count == 0)
      {
        return $"Shared layer '{sharedKeyValuePair.Key}' needs at least one routed layer to compile into.";
      }

      foreach (string target in sharedKeyValuePair.Value)
      {
        if (!featureFilenameGrammarRegistry.Layers.Contains(target, StringComparer.Ordinal))
        {
          return $"Shared layer '{sharedKeyValuePair.Key}' compiles into unregistered routed layer '{target}'.";
        }
      }

      if (sharedKeyValuePair.Value.Distinct(StringComparer.Ordinal).Count() != sharedKeyValuePair.Value.Count)
      {
        return $"Shared layer '{sharedKeyValuePair.Key}' lists a routed layer twice.";
      }
    }

    string[] suffixes = featureFilenameGrammarRegistry.AllLayers.Select(layer => $"-{layer}").ToArray();
    foreach (string a in suffixes)
    {
      foreach (string b in suffixes)
      {
        if (!string.Equals(a, b, StringComparison.Ordinal) && a.EndsWith(b, StringComparison.Ordinal))
        {
          return $"Layer suffix '{a}' nests inside '{b}' (dual glob match risk).";
        }
      }
    }

    return null;
  }

  internal static bool TryGenerate(string json, out IReadOnlyList<FeatureFilenameGrammarOutput> outputs, out string error)
  {
    outputs = [];
    if (!TryParse(json, out FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry, out error)) return false;

    string? violation = Validate(featureFilenameGrammarRegistry);
    if (violation is not null)
    {
      error = violation;
      return false;
    }

    List<FeatureFilenameGrammarOutput> generated =
    [
      new(CsRelativePath, EmitCs(featureFilenameGrammarRegistry, Families.Select(family => family.Family).ToArray())),
    ];
    generated.AddRange(Families.Select(family => new FeatureFilenameGrammarOutput(
      PropsRelativePath(family.Family),
      EmitProps(featureFilenameGrammarRegistry, family.Prefix))));

    outputs = generated;
    return true;
  }

  internal static void Write(string repoRoot, IEnumerable<FeatureFilenameGrammarOutput> outputs)
  {
    UTF8Encoding utf8Encoding = new(encoderShouldEmitUTF8Identifier: false);
    foreach (FeatureFilenameGrammarOutput featureFilenameGrammarOutput in outputs)
    {
      string path = Path.Combine(repoRoot, featureFilenameGrammarOutput.RelativePath);
      string? directory = Path.GetDirectoryName(path);
      if (!string.IsNullOrEmpty(directory))
      {
        Directory.CreateDirectory(directory);
      }

      File.WriteAllText(path, featureFilenameGrammarOutput.Text, utf8Encoding);
    }
  }

  internal static string EmitCs(FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry, IReadOnlyList<string> families)
  {
    string layerArgs = string.Join(", ", featureFilenameGrammarRegistry.AllLayers.Select(layer => $"\"{layer}\""));
    string functionEntries = string.Join("\n", SortedFunctions(featureFilenameGrammarRegistry).Select(functionKeyValuePair =>
      $"      new KeyValuePair<string, string>(\"{functionKeyValuePair.Key}\", \"{functionKeyValuePair.Value}\"),"));
    string longestFirst = string.Join("\n", LongestFirst(featureFilenameGrammarRegistry.Functions.Select(functionKeyValuePair => functionKeyValuePair.Key))
      .Select(function => $"      \"{function}\","));
    string familyArgs = string.Join(", ", families.Select(family => $"\"{family}\""));

    string text = $$"""
      // <auto-generated />
      // Generated from feature-filename-grammar.json — do not edit. Edit feature-filename-grammar.json and run dev regenerate-generated.
      #nullable enable
      namespace TimeWarp.Architecture.Analyzers;

      using System.Collections.Generic;
      using System.Collections.Immutable;

      /// <summary>SSOT-backed feature filename grammar constants (TWA0015/TWA0016).</summary>
      internal static class FeatureFilenameGrammar
      {
        /// <summary>Routed layers (own a layer-project Compile glob) PLUS registered-unrouted layers
        /// (e.g. "tests" — matched and validated by TWA0015/TWA0016/the membership guard, but compiled
        /// into no layer project) PLUS shared layers (e.g. "model" — compiled into each routed layer
        /// project in its include list). See feature-filename-grammar.json's "unroutedLayers" and
        /// "sharedLayers".</summary>
        public static readonly ImmutableHashSet<string> Layers =
          ImmutableHashSet.Create(System.StringComparer.Ordinal, {{layerArgs}});

        public static readonly ImmutableDictionary<string, string> FunctionToLayer =
          ImmutableDictionary.CreateRange(System.StringComparer.Ordinal, new[]
          {
      {{functionEntries}}
          });

        public static readonly ImmutableArray<string> FunctionsLongestFirst =
          ImmutableArray.CreateRange(new[]
          {
      {{longestFirst}}
          });

        /// <summary>Lowercase family directory names (e.g. "web", "api", "grpc") whose cohesive trees
        /// TWA0015/TWA0016 scope into; sourced from FeatureFilenameGrammarGenerator.Families
        /// (dev regenerate-generated) and cross-checked by the SSOT drift test.</summary>
        public static readonly ImmutableArray<string> Families =
          ImmutableArray.Create({{familyArgs}});
      }
      """;

    return Normalize(text);
  }

  internal static string EmitProps(FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry, string prefix)
  {
    string prefixLower = prefix.ToLowerInvariant();
    string layerAlternation = string.Join("|", LongestFirst(featureFilenameGrammarRegistry.AllLayers));

    var layerItems = featureFilenameGrammarRegistry.Layers
      .Select(layer => $"    <FeatureFilenameGrammarLayer Include=\"{layer}\" Project=\"{prefixLower}-{layer}\" />")
      .ToList();
    layerItems.AddRange(featureFilenameGrammarRegistry.UnroutedLayers
      .Select(layer => $"    <FeatureFilenameGrammarLayer Include=\"{layer}\" />"));
    layerItems.AddRange(featureFilenameGrammarRegistry.SharedLayers
      .Select(sharedKeyValuePair =>
        $"    <FeatureFilenameGrammarLayer Include=\"{sharedKeyValuePair.Key}\" Projects=\"{string.Join(";", sharedKeyValuePair.Value.Select(target => $"{prefixLower}-{target}"))}\" />"));
    string functionItems = string.Join("\n", SortedFunctions(featureFilenameGrammarRegistry).Select(functionKeyValuePair =>
      $"    <FeatureFilenameGrammarFunction Include=\"{functionKeyValuePair.Key}\" Layer=\"{functionKeyValuePair.Value}\" />"));

    string compileGroups = string.Join("\n", featureFilenameGrammarRegistry.Layers.Select(layer => $$"""
        <ItemGroup Condition="'$(MSBuildProjectName)' == '{{prefixLower}}-{{layer}}'">
      {{string.Join("\n", new[] { layer }.Concat(featureFilenameGrammarRegistry.SharedLayersInto(layer)).Select(suffix => EmitCompileGlobs(prefix, suffix)))}}
        </ItemGroup>
      """));

    string text = $$"""
      <!--
        AUTO-GENERATED from source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.json
        Do not edit by hand. Edit feature-filename-grammar.json and run dev regenerate-generated.
        Registry edit ⇒ full rebuild (analyzer incremental staleness).
        Nesting of layer suffixes is rejected at generation time (dual-match prevention).
        Hybrid includes: {{prefix}}FeatureTreeRoot (features/) and {{prefix}}PlatformTreeRoot (platform/) from
        feature-membership.targets — same -{layer} suffix → layer project mapping. Family: {{prefix}}.
      -->
      <Project>
        <PropertyGroup>
          <FeatureFilenameLayerSuffixRegex>-({{layerAlternation}})$</FeatureFilenameLayerSuffixRegex>
        </PropertyGroup>
        <ItemGroup>
      {{string.Join("\n", layerItems)}}
      {{functionItems}}
        </ItemGroup>
        <!-- Hybrid includes: require tree roots set by feature-membership.targets. -->
      {{compileGroups}}
      </Project>
      """;

    return Normalize(text);
  }

  private static string EmitCompileGlobs(string prefix, string suffix) =>
    $$"""
        <Compile Include="$({{prefix}}FeatureTreeRoot)/**/*-{{suffix}}.cs"
                 Link="features\%(RecursiveDir)%(Filename)%(Extension)" />
        <Compile Include="$({{prefix}}PlatformTreeRoot)/**/*-{{suffix}}.cs"
                 Condition="'$({{prefix}}PlatformTreeRoot)' != ''"
                 Link="platform\%(RecursiveDir)%(Filename)%(Extension)" />
    """;

  private static IEnumerable<KeyValuePair<string, string>> SortedFunctions(FeatureFilenameGrammarRegistry featureFilenameGrammarRegistry) =>
    featureFilenameGrammarRegistry.Functions.OrderBy(functionKeyValuePair => functionKeyValuePair.Key, StringComparer.Ordinal);

  private static IEnumerable<string> LongestFirst(IEnumerable<string> names) =>
    names.OrderByDescending(name => name.Length).ThenBy(name => name, StringComparer.Ordinal);

  private static string Normalize(string text) => text.ReplaceLineEndings("\n") + "\n";

  private static bool TryReadSharedLayers(
    JsonElement root,
    out List<KeyValuePair<string, IReadOnlyList<string>>> sharedLayers,
    ref string error)
  {
    sharedLayers = [];
    if (!root.TryGetProperty("sharedLayers", out JsonElement element)) return true;

    if (element.ValueKind != JsonValueKind.Object)
    {
      error = "feature-filename-grammar.json \"sharedLayers\" must be an object of layer name to routed-layer list.";
      return false;
    }

    foreach (JsonProperty jsonProperty in element.EnumerateObject())
    {
      if (jsonProperty.Value.ValueKind != JsonValueKind.Array
        || jsonProperty.Value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
      {
        error = $"Shared layer '{jsonProperty.Name}' must map to an array of routed layer names.";
        return false;
      }

      sharedLayers.Add(new KeyValuePair<string, IReadOnlyList<string>>(
        jsonProperty.Name,
        jsonProperty.Value.EnumerateArray().Select(item => item.GetString()!).ToArray()));
    }

    return true;
  }

  private static bool TryReadStrings(JsonElement root, string name, bool required, out string[] values, ref string error)
  {
    values = [];
    if (!root.TryGetProperty(name, out JsonElement element))
    {
      if (!required) return true;
      error = $"feature-filename-grammar.json needs a \"{name}\" array.";
      return false;
    }

    if (element.ValueKind != JsonValueKind.Array
      || element.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
    {
      error = $"feature-filename-grammar.json \"{name}\" must be an array of strings.";
      return false;
    }

    values = element.EnumerateArray().Select(item => item.GetString()!).ToArray();
    return true;
  }
}
