#region Purpose
// Flags template-conditional tokens (the if/elif/else/endif directives) inside comments or string
// literals, where the dotnet-new engine misreads them and truncates generated files (TWA0008).
#endregion

#region Design
// This repo IS the dotnet-new template: the engine runs C# conditional-processing over every
// generated .cs file and treats the directive tokens as live even inside comments and strings —
// an unmatched one strips content to the next end-directive or EOF, producing CS1513 in every
// generated app. Real preprocessor directives are directive trivia, which this
// analyzer never scans, so only misread occurrences are flagged.
// Not an absolute ban: the engine's own escape (the cnd:noEmit comment marker pair) disables
// conditional processing for a region, so occurrences inside such a region are exempt — that is
// the sanctioned form for analyzer-test sources embedding directives, generators emitting them,
// and prose that genuinely needs the token. The diagnostic message names both remedies.
// Self-hosting: this file is itself template content, so the directive tokens and the full marker
// text are COMPOSED at runtime rather than written literally — the raw byte sequences must never
// appear here or the engine would mangle this very file at generation time.
// Known gap: the convention-analyzers project cannot analyze itself (a project cannot be its own
// analyzer), so THIS project's sources — where the original incident happened — are guarded only
// by the composition discipline above. Everything else in source/ and tests/ is enforced.
// Hash: Composed so the raw token sequences never appear in this file.
// TokenPattern: Pattern keeps # and "if" non-adjacent (#\s*(if|…)) so the template engine does not
// see a live directive. GeneratedRegex (SYSLIB1045) — source-generated; CultureInvariant matches
// the prior Compiled instance.
// IsTextBearingToken: String-literal token kinds in all their forms, plus doc-comment text (doc
// comments are structured trivia, so their prose arrives as XML text tokens rather than comment
// trivia).
// CollectNoEmitSpans: Spans between a disable marker comment and the next enable marker (or EOF)
// are exempt — the template engine skips conditional processing there, so tokens inside are
// harmless.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public partial class TemplateConditionalTokenAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0008";

  private const string Hash = "#";
  private const string DisableMarker = "-:cnd:noEmit";
  private const string EnableMarker = "+:cnd:noEmit";

  [GeneratedRegex(@"#\s*(if|elif|else|endif)\b", RegexOptions.CultureInvariant)]
  private static partial Regex TokenPattern();

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Comment or string contains a template-conditional token",
      messageFormat:
        "'" + Hash + "{0}' inside a comment or string is processed by the dotnet-new engine and truncates the generated file; " +
        "reword it, or wrap the region in the //" + DisableMarker + " … //" + EnableMarker + " escape",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description:
        "This repository is the dotnet-new template. The template engine runs C# conditional processing " +
        "over generated .cs files and treats conditional-directive tokens as live even inside comments and " +
        "string literals, stripping content to the next end-directive or end-of-file. Reword the text, or " +
        "disable conditional processing for the region with the cnd:noEmit comment-marker pair."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxTreeAction(AnalyzeTree);
  }

  private static void AnalyzeTree(SyntaxTreeAnalysisContext syntaxTreeAnalysisContext)
  {
    SyntaxNode rootSyntaxNode = syntaxTreeAnalysisContext.Tree.GetRoot(syntaxTreeAnalysisContext.CancellationToken);

    List<TextSpan> exemptSpans = CollectNoEmitSpans(rootSyntaxNode);

    foreach (SyntaxTrivia syntaxTrivia in rootSyntaxNode.DescendantTrivia(descendIntoTrivia: true))
    {
      if (!syntaxTrivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && !syntaxTrivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
      {
        continue;
      }

      ReportMatches(syntaxTreeAnalysisContext, syntaxTrivia.ToString(), syntaxTrivia.SpanStart, exemptSpans);
    }

    foreach (SyntaxToken syntaxToken in rootSyntaxNode.DescendantTokens(descendIntoTrivia: true))
    {
      if (!IsTextBearingToken(syntaxToken))
      {
        continue;
      }

      ReportMatches(syntaxTreeAnalysisContext, syntaxToken.Text, syntaxToken.SpanStart, exemptSpans);
    }
  }

  private static bool IsTextBearingToken(SyntaxToken syntaxToken) =>
    syntaxToken.Kind() is
      SyntaxKind.StringLiteralToken or
      SyntaxKind.SingleLineRawStringLiteralToken or
      SyntaxKind.MultiLineRawStringLiteralToken or
      SyntaxKind.InterpolatedStringTextToken or
      SyntaxKind.Utf8StringLiteralToken or
      SyntaxKind.Utf8SingleLineRawStringLiteralToken or
      SyntaxKind.Utf8MultiLineRawStringLiteralToken or
      SyntaxKind.XmlTextLiteralToken;

  private static void ReportMatches(SyntaxTreeAnalysisContext syntaxTreeAnalysisContext, string text, int offset, List<TextSpan> exemptSpans)
  {
    foreach (Match match in TokenPattern().Matches(text))
    {
      var matchTextSpan = new TextSpan(offset + match.Index, match.Length);
      if (exemptSpans.Any(textSpan => textSpan.Contains(matchTextSpan.Start)))
      {
        continue;
      }

      syntaxTreeAnalysisContext.ReportDiagnostic(Diagnostic.Create(
        RuleDiagnosticDescriptor,
        Location.Create(syntaxTreeAnalysisContext.Tree, matchTextSpan),
        match.Groups[1].Value));
    }
  }

  private static List<TextSpan> CollectNoEmitSpans(SyntaxNode rootSyntaxNode)
  {
    var spans = new List<TextSpan>();
    int? openStart = null;

    foreach (SyntaxTrivia syntaxTrivia in rootSyntaxNode.DescendantTrivia(descendIntoTrivia: true))
    {
      if (!syntaxTrivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
      {
        continue;
      }

      string body = syntaxTrivia.ToString().TrimStart('/').Trim();
      if (body.StartsWith(DisableMarker, System.StringComparison.Ordinal))
      {
        openStart ??= syntaxTrivia.SpanStart;
      }
      else if (body.StartsWith(EnableMarker, System.StringComparison.Ordinal) && openStart is int start)
      {
        spans.Add(TextSpan.FromBounds(start, syntaxTrivia.Span.End));
        openStart = null;
      }
    }

    if (openStart is int unclosed)
    {
      spans.Add(TextSpan.FromBounds(unclosed, rootSyntaxNode.FullSpan.End));
    }

    return spans;
  }
}
