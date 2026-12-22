#region Purpose
// Enforce feature filename grammar: registered function segments pair with their layer (TWA0015)
// and unregistered function segments used as archetypes are rejected (TWA0016).
#endregion

#region Design
// Grammar: <name>[-<function>]-<layer>.cs under a family's feature-cohesive tree
// (web/features/, api/features/, grpc/features/ — FeatureFilenameGrammar.Families).
// Registry SSOT: feature-filename-grammar.json → FeatureFilenameGrammar.g.cs (no hand maps).
// Family list is generated too (.g.cs Families constant, sourced from
// FeatureFilenameGrammarGenerator.Families in tools/dev-cli, run by `dev regenerate-generated`) — LayerProjectFeatureMarkers and the cohesive-tree
// absolute-path check are both derived from Families × Layers, not hand-listed per family.
// web-spa is the one family-specific exception: a UI project outside the grammar's layer set
// that only the web family has, so its marker stays a literal append.
// Function match is closed-set longest-first so multi-segment functions (if registered) win
// over shorter tokens, and escape-hatch names (role-store-application.cs) stay valid —
// unregistered trailing tokens are part of <name>, not functions (do not require every
// pre-layer token to be registered).
// TWA0015: registered function + wrong layer (message lists valid pairs).
// TWA0016: a multi-segment trailing candidate that is not registered but shares the final
// segment of a registered multi-segment function (incomplete archetype name), OR an explicit
// single-segment token that matches no registered function when the author used a form that
// cannot be an escape hatch: we only flag single-segment unknowns when they equal a registered
// function under ordinal-ignore-case but not ordinal (casing), else inventing tokens is escape hatch.
// Path pitfall (spike ): FilePath arrives project-relative WITH `..` traversal
// (`web-server/../features/...`). Normalize before scoping; never exclude by bare
// `web-server/` substring. Scope with affirmative cohesive markers only:
// `../features/` (layer glob), absolute `…/web/features/…`, and collapsed
// `features/` ONLY when the original path traversed `../features/` — bare project-local
// `features/` (SPA) must stay silent even for grammar-shaped names.
// TWA0015/0016 pairing is features-tree-only. platform/ is not function-pair-checked:
// ASP.NET AuthenticationHandler files (`*-handler-server.cs`) would false-positive
// (registered function `handler` requires `-application`). Membership guard still
// requires a registered layer suffix on platform/. Documented, not accidental.
// Registry edit ⇒ full rebuild (analyzer DLLs can go stale under incremental builds).
// LayerProjectFeatureMarkers: Layer-project feature folders that are NOT the cohesive tree (exclude
// after path normalize). Generated from Families × Layers (e.g. /api-server/features/); web-spa is
// a UI project outside the grammar's layer set and only the web family has one, so it stays a
// literal append.
// AnalyzeTree: Anchor on the first token so span matching in analyzer tests is stable and a leading
// pragma can suppress the diagnostic.
// TryGetCohesiveFeatureRelativePath: Layer / SPA project feature folders are never the cohesive
// tree (including bare project-relative features/... when the project is web-spa or a layer project
// Roslyn often supplies that form for default SDK includes).
// TryGetCohesiveFeatureRelativePath: Affirmative cohesive markers only (avoid treating any
// remaining /features/ as cohesive — that collides with SPA project-relative paths). 1)
// Layer-project glob form: ../features/... (and web-server/../features/... after collapse).
// TryGetCohesiveFeatureRelativePath: After collapsing web-server/../features/hello/x.cs →
// features/hello/x.cs from a layer glob. Accept bare features/ ONLY when the original path had a
// `..` traversal into features (layer glob), not when it was a project-local features/ tree (SPA).
// TryGetCohesiveFeatureRelativePath: Absolute / repo-rooted cohesive tree:
// .../{family}/features/... (covers .../container-apps/{family}/features/... as a substring).
// CollapseDotDot: Preserve leading slash for absolute paths.
// Parse: Longest-first closed-set function match at the end of pre-layer.
// Parse: No registered function matched → escape hatch (<name>-<layer>.cs), including multi-hyphen
// names. Multi-segment incomplete-function machinery was removed: the registry only has
// single-segment functions (handler, endpoint). Reintroduce when a multi-segment function is
// registered.
// Parse: Case-only mismatch against a registered function (e.g. -Handler- vs -handler-).
// Parse: Differ only by case → treat as unregistered spelling of a known function.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FeatureFilenameGrammarAnalyzer : DiagnosticAnalyzer
{
  public const string PairingMismatchId = "TWA0015";
  public const string UnregisteredFunctionId = "TWA0016";

  private const string Category = "Naming";

  private static readonly string[] LayerProjectFeatureMarkers = BuildLayerProjectFeatureMarkers();

  private static string[] BuildLayerProjectFeatureMarkers()
  {
    List<string> markers = [];
    foreach (string family in FeatureFilenameGrammar.Families)
    {
      foreach (string layer in FeatureFilenameGrammar.Layers)
      {
        markers.Add($"/{family}-{layer}/features/");
      }
    }

    markers.Add("/web-spa/features/");
    return markers.ToArray();
  }

  private static readonly DiagnosticDescriptor PairingMismatchRuleDiagnosticDescriptor =
    new
    (
      PairingMismatchId,
      title: "Feature filename function/layer segments disagree",
      messageFormat: "File '{0}': function '-{1}-' is registered to layer '-{2}' — rename to end '-{1}-{2}' or remove the function segment (registered pairs: {3})",
      category: Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Feature files follow <name>[-<function>]-<layer>.cs; a registered function segment must pair with its registered layer (see feature-filename-grammar.json)."
    );

  private static readonly DiagnosticDescriptor UnregisteredFunctionRuleDiagnosticDescriptor =
    new
    (
      UnregisteredFunctionId,
      title: "Feature filename uses an unregistered function segment",
      messageFormat: "File '{0}': '-{1}-' is not a registered function segment (use a registered function ({2}), fix the spelling, or use the escape-hatch form '<name>-<layer>' with no function segment)",
      category: Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Function segments are a closed set from feature-filename-grammar.json (longest-first match). Escape-hatch files omit the function segment entirely."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(PairingMismatchRuleDiagnosticDescriptor, UnregisteredFunctionRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxTreeAction(AnalyzeTree);
  }

  private static void AnalyzeTree(SyntaxTreeAnalysisContext syntaxTreeAnalysisContext)
  {
    string? relativePath = TryGetCohesiveFeatureRelativePath(syntaxTreeAnalysisContext.Tree.FilePath);
    if (relativePath is null)
    {
      return;
    }

    string fileName = Path.GetFileName(relativePath);
    if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
    {
      return;
    }

    string stem = fileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
      ? fileName.Substring(0, fileName.Length - 3)
      : fileName;

    GrammarParse grammarParse = Parse(stem);
    if (grammarParse.GrammarParseKind == GrammarParseKind.NotApplicable)
    {
      return;
    }

    SyntaxNode rootSyntaxNode = syntaxTreeAnalysisContext.Tree.GetRoot(syntaxTreeAnalysisContext.CancellationToken);
    SyntaxToken firstSyntaxToken = rootSyntaxNode.GetFirstToken();
    if (firstSyntaxToken.RawKind == 0)
    {
      return;
    }

    Location location = firstSyntaxToken.GetLocation();

    if (grammarParse.GrammarParseKind == GrammarParseKind.PairingMismatch)
    {
      syntaxTreeAnalysisContext.ReportDiagnostic
      (
        Diagnostic.Create
        (
          PairingMismatchRuleDiagnosticDescriptor,
          location,
          fileName,
          grammarParse.Function,
          grammarParse.RequiredLayer,
          FormatRegisteredPairs()
        )
      );
      return;
    }

    if (grammarParse.GrammarParseKind == GrammarParseKind.UnregisteredFunction)
    {
      syntaxTreeAnalysisContext.ReportDiagnostic
      (
        Diagnostic.Create
        (
          UnregisteredFunctionRuleDiagnosticDescriptor,
          location,
          fileName,
          grammarParse.Function,
          FormatRegisteredFunctions()
        )
      );
    }
  }

  internal static string? TryGetCohesiveFeatureRelativePath(string? filePath)
  {
    if (string.IsNullOrEmpty(filePath))
    {
      return null;
    }

    string normalized = NormalizePath(filePath);
    string collapsed = CollapseDotDot(normalized);

    if (IsLayerProjectFeaturesPath(collapsed))
    {
      return null;
    }

    if (normalized.StartsWith("../features/", StringComparison.Ordinal)
        || normalized.Contains("/../features/", StringComparison.Ordinal)
        || collapsed.StartsWith("../features/", StringComparison.Ordinal))
    {
      return collapsed;
    }

    if (collapsed.StartsWith("features/", StringComparison.Ordinal)
        && (normalized.Contains("../features/", StringComparison.Ordinal)
            || normalized.Contains("/../features/", StringComparison.Ordinal)
            || normalized.StartsWith("../features/", StringComparison.Ordinal)))
    {
      return collapsed;
    }

    foreach (string family in FeatureFilenameGrammar.Families)
    {
      if (collapsed.Contains($"/{family}/features/", StringComparison.Ordinal))
      {
        return collapsed;
      }
    }

    return null;
  }

  private static bool IsLayerProjectFeaturesPath(string collapsedPath)
  {
    for (int i = 0; i < LayerProjectFeatureMarkers.Length; i++)
    {
      if (collapsedPath.Contains(LayerProjectFeatureMarkers[i], StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  internal static string NormalizePath(string path) => path.Replace('\\', '/');

  internal static string CollapseDotDot(string path)
  {
    string[] parts = path.Split('/');
    List<string> stack = new(parts.Length);
    foreach (string part in parts)
    {
      if (part is "." or "")
      {
        if (part is "" && stack.Count == 0)
        {
          stack.Add("");
        }

        continue;
      }

      if (part == ".." && stack.Count > 0 && stack[stack.Count - 1] is not (".." or ""))
      {
        stack.RemoveAt(stack.Count - 1);
        continue;
      }

      stack.Add(part);
    }

    if (stack.Count == 0)
    {
      return "";
    }

    if (stack[0] is "")
    {
      return "/" + string.Join("/", stack.Skip(1));
    }

    return string.Join("/", stack);
  }

  internal static GrammarParse Parse(string stemWithoutExtension)
  {
    if (string.IsNullOrEmpty(stemWithoutExtension))
    {
      return GrammarParse.NotApplicableGrammarParse;
    }

    string? layer = null;
    string preLayer = stemWithoutExtension;
    foreach (string candidate in FeatureFilenameGrammar.Layers.OrderByDescending(static l => l.Length))
    {
      string suffix = "-" + candidate;
      if (stemWithoutExtension.EndsWith(suffix, StringComparison.Ordinal))
      {
        layer = candidate;
        preLayer = stemWithoutExtension.Substring(0, stemWithoutExtension.Length - suffix.Length);
        break;
      }
    }

    if (layer is null)
    {
      return GrammarParse.NotApplicableGrammarParse;
    }

    if (preLayer.Length == 0)
    {
      return GrammarParse.NotApplicableGrammarParse;
    }

    foreach (string function in FeatureFilenameGrammar.FunctionsLongestFirst)
    {
      if (preLayer.Equals(function, StringComparison.Ordinal)
          || preLayer.EndsWith("-" + function, StringComparison.Ordinal))
      {
        string requiredLayer = FeatureFilenameGrammar.FunctionToLayer[function];
        if (!string.Equals(layer, requiredLayer, StringComparison.Ordinal))
        {
          return GrammarParse.Mismatch(function, requiredLayer, layer);
        }

        return GrammarParse.OkGrammarParse;
      }
    }

    foreach (string function in FeatureFilenameGrammar.FunctionsLongestFirst)
    {
      if (preLayer.Equals(function, StringComparison.OrdinalIgnoreCase)
          || preLayer.EndsWith("-" + function, StringComparison.OrdinalIgnoreCase))
      {
        string actual = ExtractTrailingIgnoreCase(preLayer, function);
        return GrammarParse.Unregistered(actual);
      }
    }

    return GrammarParse.OkGrammarParse;
  }

  private static string ExtractTrailingIgnoreCase(string preLayer, string function)
  {
    if (preLayer.Length >= function.Length)
    {
      return preLayer.Substring(preLayer.Length - function.Length);
    }

    return preLayer;
  }

  private static string FormatRegisteredPairs()
  {
    IEnumerable<string> pairs = FeatureFilenameGrammar.FunctionToLayer
      .OrderBy(static keyValuePair => keyValuePair.Key, StringComparer.Ordinal)
      .Select(static keyValuePair => $"-{keyValuePair.Key}- ⇒ -{keyValuePair.Value}");
    return string.Join(", ", pairs);
  }

  private static string FormatRegisteredFunctions()
  {
    IEnumerable<string> names = FeatureFilenameGrammar.FunctionsLongestFirst
      .OrderBy(static f => f, StringComparer.Ordinal)
      .Select(static f => $"-{f}-");
    return string.Join(", ", names);
  }

  internal enum GrammarParseKind
  {
    NotApplicable,
    Ok,
    PairingMismatch,
    UnregisteredFunction,
  }

  internal readonly struct GrammarParse
  {
    public GrammarParseKind GrammarParseKind { get; }
    public string? Function { get; }
    public string? RequiredLayer { get; }
    public string? ActualLayer { get; }

    private GrammarParse(GrammarParseKind grammarParseKind, string? function, string? requiredLayer, string? actualLayer)
    {
      GrammarParseKind = grammarParseKind;
      Function = function;
      RequiredLayer = requiredLayer;
      ActualLayer = actualLayer;
    }

    public static GrammarParse NotApplicableGrammarParse { get; } = new(GrammarParseKind.NotApplicable, null, null, null);
    public static GrammarParse OkGrammarParse { get; } = new(GrammarParseKind.Ok, null, null, null);

    public static GrammarParse Mismatch(string function, string requiredLayer, string actualLayer) =>
      new(GrammarParseKind.PairingMismatch, function, requiredLayer, actualLayer);

    public static GrammarParse Unregistered(string function) =>
      new(GrammarParseKind.UnregisteredFunction, function, null, null);
  }
}
