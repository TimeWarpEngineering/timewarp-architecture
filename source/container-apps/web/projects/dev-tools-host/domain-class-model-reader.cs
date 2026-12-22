#region Purpose
// Give Ramani's single-file class reader the domain profile compiled beside the app's models.
#endregion

#region Design
// Ramani.DevTools beta.34 supplies framework and Ramani metadata but no project source references.
// Convert both file-scoped namespaces to blocks in memory and append the profile after the model
// so Ramani's diagnostics and element links retain their original model lines. Identity compiles
// the same profile under its own namespace (CompileDomainProfile in timewarp-identity.csproj).
// Profiles also reads two column lengths from the web-ids source shared with contracts.
// Resolve from the catalog file so repository overrides and generated apps use their own source.
// Fall back to Ramani's normal diagnostics when the profile is unavailable.
#endregion

namespace TimeWarp.Architecture.Web.DevToolsHost;

internal sealed class DomainClassModelReader : IDiagramModelReader
{
  private readonly RamaniClassModelReader RamaniClassModelReader = new();

  public DiagramKind DiagramKind => RamaniClassModelReader.DiagramKind;

  public string Marker => RamaniClassModelReader.Marker;

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    return RamaniClassModelReader.Read(WithProfile(sourceFile));
  }

  private static SourceFile WithProfile(SourceFile sourceFile)
  {
    string relativePath = sourceFile.RelativePath.Replace('\\', '/');
    bool identity = relativePath.StartsWith("source/libraries/timewarp-identity/", StringComparison.Ordinal);
    if (!sourceFile.Text.Contains("DomainProfile", StringComparison.Ordinal)
      || !sourceFile.FilePath.Replace('\\', '/').EndsWith(relativePath, StringComparison.Ordinal)
      || sourceFile.SyntaxTree.GetCompilationUnitRoot().Members.FirstOrDefault() is not FileScopedNamespaceDeclarationSyntax modelFileScopedNamespaceDeclarationSyntax
      || modelFileScopedNamespaceDeclarationSyntax.SemicolonToken.IsMissing)
    {
      return sourceFile;
    }

    string root = sourceFile.FilePath[..^relativePath.Length];
    string web = Path.Combine(root, "source/container-apps/web");
    string? identityNamespace = identity ? $"{modelFileScopedNamespaceDeclarationSyntax.Name}.DomainModel" : null;
    string profile = ReadNamespaceBlock(Path.Combine(web, "platform/domain-model/domain-profile-model.cs"), identityNamespace);
    if (profile.Length == 0)
    {
      return sourceFile;
    }

    string limits = sourceFile.Text.Contains("ProfileAvatarLimits.", StringComparison.Ordinal)
      ? ReadNamespaceBlock(Path.Combine(web, "features/profile/profile-avatar-limits-ids.cs"))
      : string.Empty;
    int separator = modelFileScopedNamespaceDeclarationSyntax.SemicolonToken.SpanStart;
    string model = sourceFile.Text.Remove(separator, 1).Insert(separator, "{");
    return new SourceFile(sourceFile.FilePath, sourceFile.RelativePath, $"{model}\n}}\n{profile}\n{limits}");
  }

  private static string ReadNamespaceBlock(string path, string? namespaceOverride = null)
  {
    string text;
    try
    {
      text = File.ReadAllText(path);
    }
    catch (IOException)
    {
      return string.Empty;
    }
    catch (UnauthorizedAccessException)
    {
      return string.Empty;
    }

    if (CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot().Members.FirstOrDefault() is not FileScopedNamespaceDeclarationSyntax fileScopedNamespaceDeclarationSyntax
      || fileScopedNamespaceDeclarationSyntax.SemicolonToken.IsMissing)
    {
      return string.Empty;
    }

    string name = namespaceOverride ?? fileScopedNamespaceDeclarationSyntax.Name.ToString();
    return $"namespace {name} {{\n{text[fileScopedNamespaceDeclarationSyntax.SemicolonToken.Span.End..]}\n}}";
  }
}
