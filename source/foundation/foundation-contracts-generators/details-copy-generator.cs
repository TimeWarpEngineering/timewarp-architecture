#region Purpose
// Emits Command.From(I*Details) and a real Response.Clone for edit-form contracts.
#endregion

#region Design
// The generator lives in foundation-contracts-generators because only that analyzer reference
// can add members to web-contracts. Convention analyzers report TWA0047–TWA0049; this generator
// stays silent when the type is not partial, already has From or Clone (including an explicit
// ICloneable.Clone), or has no parameterless constructor. Those answers come from
// DetailsCopyClassification.
// Version and other non-interface members stay off I*Details. From ends by calling the classic
// partial method CopyBeyondDetails(Command command, I*Details source). No access modifier, so a
// missing implementation is erased. UpdateSiteSettings.Command implements it for Version.
// Clone is MemberwiseClone plus a fresh collection (and ICloneable reference) for every field
// the snapshot must not share. Get-only and init-only auto-properties are written through
// UnsafeAccessor on the backing field, so Guard in the constructor does not run again during a
// state rollback. TimeWarp.State calls ICloneable.Clone when that interface is present and
// otherwise copies backing fields itself; once Clone exists, the generated method is the copy.
#endregion

namespace TimeWarp.Foundation.Contracts.Generators;

[Generator]
public sealed class DetailsCopyGenerator : IIncrementalGenerator
{
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<DetailsCopyOutput> outputsIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider(
        static (syntaxNode, _) => syntaxNode is ClassDeclarationSyntax { Identifier.ValueText: "Command" or "Response" },
        static (generatorSyntaxContext, cancellationToken) => Read(generatorSyntaxContext, cancellationToken))
      .Where(static detailsCopyOutput => detailsCopyOutput.HintName.Length > 0);

    context.RegisterSourceOutput(
      outputsIncrementalValuesProvider,
      static (sourceProductionContext, detailsCopyOutput) => sourceProductionContext.AddSource(detailsCopyOutput.HintName, SourceText.From(detailsCopyOutput.Source, Encoding.UTF8)));
  }

  private static DetailsCopyOutput Read(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.Node is not ClassDeclarationSyntax classDeclarationSyntax)
    {
      return DetailsCopyOutput.NoneDetailsCopyOutput;
    }

    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(classDeclarationSyntax, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
    {
      return DetailsCopyOutput.NoneDetailsCopyOutput;
    }

    if (namedTypeSymbol.DeclaringSyntaxReferences.Length == 0)
    {
      return DetailsCopyOutput.NoneDetailsCopyOutput;
    }

    SyntaxReference firstSyntaxReference = namedTypeSymbol.DeclaringSyntaxReferences[0];
    if (!firstSyntaxReference.SyntaxTree.Equals(classDeclarationSyntax.SyntaxTree) || firstSyntaxReference.Span != classDeclarationSyntax.Span)
    {
      return DetailsCopyOutput.NoneDetailsCopyOutput;
    }

    DetailsPlan? detailsPlan = DetailsCopyReader.TryPlan(namedTypeSymbol, cancellationToken);
    if (detailsPlan is null)
    {
      return DetailsCopyOutput.NoneDetailsCopyOutput;
    }

    string hint = "DetailsCopy." + Sanitize(namedTypeSymbol.ToDisplayString()) + ".g.cs";
    return new DetailsCopyOutput(hint, DetailsCopyEmitter.Emit(detailsPlan));
  }

  private static string Sanitize(string display)
  {
    char[] chars = display.ToCharArray();
    for (int index = 0; index < chars.Length; index++)
    {
      char current = chars[index];
      if (current is not ('.' or '_') && !char.IsLetterOrDigit(current))
      {
        chars[index] = '_';
      }
    }

    return new string(chars);
  }
}
