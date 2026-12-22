#region Purpose
// TWA0047–TWA0049: a mutable I*Details response must not share itself through Clone, and the
// command or response must be partial so From and Clone can be generated.
#endregion

#region Design
// I*Details, mutability, the partial chain, From, Clone, and the parameterless constructor are
// DetailsCopyClassification, shared with the generator and ContractAgreementAnalyzer. Identity
// Clone is only an error on a Response whose details interface has a non-init setter. An explicit
// ICloneable.Clone is that Clone. Immutable Clone => this stays legal. TWA0048 names each
// non-partial type in the nesting chain. TWA0049 is the parameterless-constructor gap, and only
// after the chain is already partial. Generated Clone is not re-analyzed
// (GeneratedCodeAnalysisFlags.None); a real MemberwiseClone body does not return this, so it
// stays quiet.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DetailsCopyAnalyzer : DiagnosticAnalyzer
{
  public const string IdentityCloneId = "TWA0047";

  public const string PartialId = "TWA0048";

  public const string ConstructorId = "TWA0049";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor IdentityCloneRuleDiagnosticDescriptor = new(
    IdentityCloneId,
    title: "Mutable details response must not clone as itself",
    messageFormat: "'{0}' implements {1} with setters and Clone returns this, so a TimeWarp.State snapshot shares the instance; delete the identity Clone and mark the class partial so a deep Clone is generated",
    Category,
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "TimeWarp.State calls ICloneable.Clone when the response implements it. Clone() => this shares the mutable instance with the snapshot.");

  private static readonly DiagnosticDescriptor PartialRuleDiagnosticDescriptor = new(
    PartialId,
    title: "Details command or response must be partial",
    messageFormat: "'{0}' must be partial so {1} can be generated for '{2}'",
    Category,
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "From and Clone are generated into a partial class. A non-partial command, response, or containing type blocks that copy.");

  private static readonly DiagnosticDescriptor ConstructorRuleDiagnosticDescriptor = new(
    ConstructorId,
    title: "Details command needs a parameterless constructor",
    messageFormat: "'{0}' has no parameterless constructor, so From({1}) is not generated",
    Category,
    DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "From constructs the command with new() before copying interface members. A command that only has parameterized constructors is left unchanged.");

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    ImmutableArray.Create(IdentityCloneRuleDiagnosticDescriptor, PartialRuleDiagnosticDescriptor, ConstructorRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
  }

  private static void AnalyzeNamedType(SymbolAnalysisContext symbolAnalysisContext)
  {
    if (symbolAnalysisContext.Symbol is not INamedTypeSymbol namedTypeSymbol)
    {
      return;
    }

    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsStatic || namedTypeSymbol.IsAbstract || namedTypeSymbol.IsGenericType)
    {
      return;
    }

    if (namedTypeSymbol.Name is not ("Command" or "Response"))
    {
      return;
    }

    List<INamedTypeSymbol> details = DetailsCopyClassification.DetailsInterfaces(namedTypeSymbol);
    if (details.Count == 0)
    {
      return;
    }

    if (namedTypeSymbol.Name == "Command")
    {
      AnalyzeCommand(symbolAnalysisContext, namedTypeSymbol, details);
    }

    if (namedTypeSymbol.Name == "Response")
    {
      AnalyzeResponse(symbolAnalysisContext, namedTypeSymbol, details);
    }
  }

  private static void AnalyzeCommand(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol namedTypeSymbol, List<INamedTypeSymbol> details)
  {
    List<INamedTypeSymbol> missing = [];
    foreach (INamedTypeSymbol ifaceNamedTypeSymbol in details)
    {
      if (!DetailsCopyClassification.HasFrom(namedTypeSymbol, ifaceNamedTypeSymbol))
      {
        missing.Add(ifaceNamedTypeSymbol);
      }
    }

    if (missing.Count == 0)
    {
      return;
    }

    if (!DetailsCopyClassification.IsPartialChain(namedTypeSymbol, symbolAnalysisContext.CancellationToken))
    {
      ReportNonPartial(symbolAnalysisContext, namedTypeSymbol, "From");
      return;
    }

    if (!DetailsCopyClassification.HasParameterlessConstructor(namedTypeSymbol))
    {
      string names = string.Join(", ", missing.Select(static ifaceNamedTypeSymbol => ifaceNamedTypeSymbol.Name));
      Location location = namedTypeSymbol.Locations.FirstOrDefault() ?? Location.None;
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(ConstructorRuleDiagnosticDescriptor, location, namedTypeSymbol.Name, names));
    }
  }

  private static void AnalyzeResponse(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol namedTypeSymbol, List<INamedTypeSymbol> details)
  {
    INamedTypeSymbol? mutableNamedTypeSymbol = null;
    foreach (INamedTypeSymbol ifaceNamedTypeSymbol in details)
    {
      if (DetailsCopyClassification.IsMutable(ifaceNamedTypeSymbol))
      {
        mutableNamedTypeSymbol = ifaceNamedTypeSymbol;
        break;
      }
    }

    if (mutableNamedTypeSymbol is null)
    {
      return;
    }

    bool identity = CloneReturnsThis(namedTypeSymbol, symbolAnalysisContext.CancellationToken);
    if (identity)
    {
      foreach (Location location in IdentityCloneLocations(namedTypeSymbol, symbolAnalysisContext.CancellationToken))
      {
        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(IdentityCloneRuleDiagnosticDescriptor, location, namedTypeSymbol.Name, mutableNamedTypeSymbol.Name));
      }
    }

    if (!DetailsCopyClassification.IsPartialChain(namedTypeSymbol, symbolAnalysisContext.CancellationToken)
      && (!DetailsCopyClassification.HasClone(namedTypeSymbol) || identity))
    {
      ReportNonPartial(symbolAnalysisContext, namedTypeSymbol, "Clone");
    }
  }

  private static void ReportNonPartial(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol namedTypeSymbol, string generatedMember)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      foreach (SyntaxReference syntaxReference in currentNamedTypeSymbol.DeclaringSyntaxReferences)
      {
        if (syntaxReference.GetSyntax(symbolAnalysisContext.CancellationToken) is not TypeDeclarationSyntax typeDeclarationSyntax)
        {
          continue;
        }

        if (typeDeclarationSyntax.Modifiers.Any(static syntaxToken => syntaxToken.IsKind(SyntaxKind.PartialKeyword)))
        {
          continue;
        }

        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(
          PartialRuleDiagnosticDescriptor,
          typeDeclarationSyntax.Identifier.GetLocation(),
          currentNamedTypeSymbol.Name,
          generatedMember,
          namedTypeSymbol.Name));
      }
    }
  }

  private static bool CloneReturnsThis(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    foreach (IMethodSymbol methodSymbol in DetailsCopyClassification.CloneMethods(namedTypeSymbol))
    {
      foreach (SyntaxReference syntaxReference in methodSymbol.DeclaringSyntaxReferences)
      {
        if (syntaxReference.GetSyntax(cancellationToken) is MethodDeclarationSyntax methodDeclarationSyntax && ReturnsThis(methodDeclarationSyntax))
        {
          return true;
        }
      }
    }

    return false;
  }

  private static IEnumerable<Location> IdentityCloneLocations(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    foreach (IMethodSymbol methodSymbol in DetailsCopyClassification.CloneMethods(namedTypeSymbol))
    {
      foreach (SyntaxReference syntaxReference in methodSymbol.DeclaringSyntaxReferences)
      {
        if (syntaxReference.GetSyntax(cancellationToken) is MethodDeclarationSyntax methodDeclarationSyntax && ReturnsThis(methodDeclarationSyntax))
        {
          yield return methodDeclarationSyntax.Identifier.GetLocation();
        }
      }
    }
  }

  private static bool ReturnsThis(MethodDeclarationSyntax methodDeclarationSyntax)
  {
    if (methodDeclarationSyntax.ExpressionBody is not null)
    {
      return IsThis(methodDeclarationSyntax.ExpressionBody.Expression);
    }

    if (methodDeclarationSyntax.Body is null)
    {
      return false;
    }

    bool sawReturn = false;
    foreach (ReturnStatementSyntax returnStatementSyntax in methodDeclarationSyntax.Body.DescendantNodes().OfType<ReturnStatementSyntax>())
    {
      if (!IsMethodReturn(returnStatementSyntax, methodDeclarationSyntax))
      {
        continue;
      }

      sawReturn = true;
      if (!IsThis(returnStatementSyntax.Expression))
      {
        return false;
      }
    }

    return sawReturn;
  }

  private static bool IsMethodReturn(ReturnStatementSyntax returnStatementSyntax, MethodDeclarationSyntax methodDeclarationSyntax)
  {
    for (SyntaxNode? currentSyntaxNode = returnStatementSyntax.Parent; currentSyntaxNode is not null && currentSyntaxNode != methodDeclarationSyntax; currentSyntaxNode = currentSyntaxNode.Parent)
    {
      if (currentSyntaxNode is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsThis(ExpressionSyntax? expressionSyntax)
  {
    return expressionSyntax switch
    {
      ThisExpressionSyntax => true,
      CastExpressionSyntax castExpressionSyntax => IsThis(castExpressionSyntax.Expression),
      ParenthesizedExpressionSyntax parenthesizedExpressionSyntax => IsThis(parenthesizedExpressionSyntax.Expression),
      BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } binaryExpressionSyntax => IsThis(binaryExpressionSyntax.Left),
      _ => false
    };
  }
}
