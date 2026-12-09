#region Purpose
// Loads the public search corpus from discovery files, anonymous pages, OpenAPI operations, and agent skills.
#endregion

#region Design
// WebRootFileProvider first, then the physical sibling ../web-spa/wwwroot, so a Development host
// whose static-web-asset provider misses wwwroot still indexes the template files. A published app
// is served by the provider and does not need the fallback. llms.txt, auth.md, and index.md are
// required: if any cannot be read the corpus is unavailable and the failure is not cached.
// Skills are best-effort and deduped by root-relative path. Pages come from PageRegistry.All
// (Navigable only) through AgentSiteSearch.IsPublicPage. A page is anonymous when its policy equals
// AuthorizationConstants.Policies.Anonymous; the comparison is here because web-application cannot
// see web-spa. Operations come from EndpointDataSource read on first search, after Map, through
// AgentSiteSearch.IsPublicOperation. Request examples are not indexed. A successful load is cached for the process.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AgentDiscoveryWebRoot
{
  public const int MaxChars = 256_000;

  public static string? ReadText(IWebHostEnvironment webHostEnvironment, string relativePath)
  {
    ArgumentNullException.ThrowIfNull(webHostEnvironment);
    ArgumentNullException.ThrowIfNull(relativePath);
    string normalized = relativePath.TrimStart('/').Replace('\\', '/');
    string? fromProvider = ReadProvider(webHostEnvironment.WebRootFileProvider, normalized);
    if (fromProvider is not null)
    {
      return fromProvider;
    }

    string? physicalPath = PhysicalPath(webHostEnvironment, normalized);
    if (physicalPath is null || !File.Exists(physicalPath))
    {
      return null;
    }

    return ReadFile(physicalPath);
  }

  public static string PhysicalRoot(IWebHostEnvironment webHostEnvironment) =>
    Path.GetFullPath(Path.Combine(webHostEnvironment.ContentRootPath, "..", "web-spa", "wwwroot"));

  public static string? PhysicalPath(IWebHostEnvironment webHostEnvironment, string normalizedRelativePath)
  {
    string root = PhysicalRoot(webHostEnvironment);
    string fullPath = Path.GetFullPath(Path.Combine(root, normalizedRelativePath));
    string separator = Path.DirectorySeparatorChar.ToString();
    string prefix = root.EndsWith(separator, StringComparison.Ordinal) ? root : root + separator;
    if (!fullPath.StartsWith(prefix, StringComparison.Ordinal) && !string.Equals(fullPath, root, StringComparison.Ordinal))
    {
      return null;
    }

    return fullPath;
  }

  private static string? ReadProvider(Microsoft.Extensions.FileProviders.IFileProvider fileProvider, string normalizedRelativePath)
  {
    Microsoft.Extensions.FileProviders.IFileInfo fileInfo = fileProvider.GetFileInfo(normalizedRelativePath);
    if (!fileInfo.Exists || fileInfo.IsDirectory)
    {
      return null;
    }

    using Stream stream = fileInfo.CreateReadStream();
    return ReadStream(stream);
  }

  private static string ReadFile(string physicalPath)
  {
    using FileStream fileStream = File.OpenRead(physicalPath);
    return ReadStream(fileStream);
  }

  private static string ReadStream(Stream stream)
  {
    using StreamReader streamReader = new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: false);
    char[] buffer = new char[MaxChars];
    int read = streamReader.Read(buffer, 0, buffer.Length);
    return new string(buffer, 0, read);
  }
}

internal sealed class WebAgentSiteSearchCorpus : IAgentSiteSearchCorpus
{
  private const string SkillsDirectory = ".well-known/agent-skills";

  private static readonly string[] RequiredRelativePaths = ["llms.txt", "auth.md", "index.md"];

  private readonly IWebHostEnvironment WebHostEnvironment;
  private readonly IServiceProvider ServiceProvider;
  private readonly Lock LoadLock = new();
  private IReadOnlyList<AgentSiteDocument>? CachedAgentSiteDocuments;

  public WebAgentSiteSearchCorpus(IWebHostEnvironment webHostEnvironment, IServiceProvider serviceProvider)
  {
    ArgumentNullException.ThrowIfNull(webHostEnvironment);
    ArgumentNullException.ThrowIfNull(serviceProvider);
    WebHostEnvironment = webHostEnvironment;
    ServiceProvider = serviceProvider;
  }

  public Task<IReadOnlyList<AgentSiteDocument>?> LoadAsync(CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (LoadLock)
    {
      if (CachedAgentSiteDocuments is not null)
      {
        return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(CachedAgentSiteDocuments);
      }

      try
      {
        List<AgentSiteDocument> documents = [];
        HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
        if (!TryAddRequired(documents, paths))
        {
          return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(null);
        }

        AddSkills(documents, paths);
        AddPages(documents, paths);
        AddOperations(documents);
        CachedAgentSiteDocuments = documents;
        return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(CachedAgentSiteDocuments);
      }
      catch (IOException)
      {
        return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(null);
      }
      catch (UnauthorizedAccessException)
      {
        return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(null);
      }
      catch (InvalidOperationException)
      {
        return Task.FromResult<IReadOnlyList<AgentSiteDocument>?>(null);
      }
    }
  }

  private bool TryAddRequired(List<AgentSiteDocument> documents, HashSet<string> paths)
  {
    foreach (string relativePath in RequiredRelativePaths)
    {
      string? text = AgentDiscoveryWebRoot.ReadText(WebHostEnvironment, relativePath);
      if (text is null)
      {
        return false;
      }

      AddDocument(documents, paths, "/" + relativePath, text);
    }

    return true;
  }

  private void AddSkills(List<AgentSiteDocument> documents, HashSet<string> paths)
  {
    WalkProvider(WebHostEnvironment.WebRootFileProvider, SkillsDirectory, documents, paths);
    string? skillsRoot = AgentDiscoveryWebRoot.PhysicalPath(WebHostEnvironment, SkillsDirectory);
    if (skillsRoot is null || !Directory.Exists(skillsRoot))
    {
      return;
    }

    string physicalRoot = AgentDiscoveryWebRoot.PhysicalRoot(WebHostEnvironment);
    foreach (string file in Directory.EnumerateFiles(skillsRoot, "SKILL.md", SearchOption.AllDirectories))
    {
      string relative = Path.GetRelativePath(physicalRoot, file).Replace('\\', '/');
      string? text = AgentDiscoveryWebRoot.ReadText(WebHostEnvironment, relative);
      if (text is null)
      {
        continue;
      }

      AddDocument(documents, paths, "/" + relative, text);
    }
  }

  private void WalkProvider(Microsoft.Extensions.FileProviders.IFileProvider fileProvider, string directory, List<AgentSiteDocument> documents, HashSet<string> paths)
  {
    Microsoft.Extensions.FileProviders.IDirectoryContents directoryContents = fileProvider.GetDirectoryContents(directory);
    if (!directoryContents.Exists)
    {
      return;
    }

    foreach (Microsoft.Extensions.FileProviders.IFileInfo fileInfo in directoryContents)
    {
      string child = directory + "/" + fileInfo.Name;
      if (fileInfo.IsDirectory)
      {
        WalkProvider(fileProvider, child, documents, paths);
        continue;
      }

      if (!fileInfo.Name.Equals("SKILL.md", StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      string? text = AgentDiscoveryWebRoot.ReadText(WebHostEnvironment, child);
      if (text is null)
      {
        continue;
      }

      AddDocument(documents, paths, "/" + child, text);
    }
  }

  private static void AddPages(List<AgentSiteDocument> documents, HashSet<string> paths)
  {
    foreach (TimeWarp.Architecture.PageRegistryEntry pageRegistryEntry in TimeWarp.Architecture.PageRegistry.All)
    {
      bool isAnonymous = string.Equals(pageRegistryEntry.Policy, AuthorizationConstants.Policies.Anonymous, StringComparison.Ordinal);
      if (!AgentSiteSearch.IsPublicPage(isAnonymous, pageRegistryEntry.Url))
      {
        continue;
      }

      string text = pageRegistryEntry.Title + "\n" + pageRegistryEntry.Description;
      AddPrepared(documents, paths, pageRegistryEntry.Title, pageRegistryEntry.Url, text);
    }
  }

  private void AddOperations(List<AgentSiteDocument> documents)
  {
    EndpointDataSource? endpointDataSource = ServiceProvider.GetService<EndpointDataSource>();
    if (endpointDataSource is null)
    {
      return;
    }

    HashSet<string> verbsAndPaths = new(StringComparer.OrdinalIgnoreCase);
    foreach (Endpoint endpoint in endpointDataSource.Endpoints)
    {
      if (endpoint is not RouteEndpoint routeEndpoint)
      {
        continue;
      }

      EndpointDefinition? endpointDefinition = routeEndpoint.Metadata.GetMetadata<EndpointDefinition>();
      if (endpointDefinition is null)
      {
        continue;
      }

      string path = routeEndpoint.RoutePattern.RawText ?? "";
      if (path.Length == 0)
      {
        continue;
      }

      if (!path.StartsWith('/', StringComparison.Ordinal))
      {
        path = "/" + path;
      }

      if (!AgentSiteSearch.IsPublicOperation(path, PoliciesOf(endpointDefinition)))
      {
        continue;
      }

      string[] verbs = endpointDefinition.Verbs;
      if (verbs.Length == 0)
      {
        IHttpMethodMetadata? httpMethodMetadata = routeEndpoint.Metadata.GetMetadata<IHttpMethodMetadata>();
        verbs = httpMethodMetadata is null ? [] : [.. httpMethodMetadata.HttpMethods];
      }

      string summary = endpointDefinition.EndpointSummary?.Summary ?? "";
      string description = endpointDefinition.EndpointSummary?.Description ?? "";
      foreach (string verb in verbs)
      {
        string key = verb.ToUpperInvariant() + " " + path;
        if (!verbsAndPaths.Add(key))
        {
          continue;
        }

        string title = string.IsNullOrWhiteSpace(summary) ? key : summary;
        string text = key + "\n" + summary + "\n" + description;
        documents.Add(new AgentSiteDocument(title, path, text));
      }
    }
  }

  private static IEnumerable<string> PoliciesOf(EndpointDefinition endpointDefinition)
  {
    if (!string.IsNullOrEmpty(endpointDefinition.SecurityPolicyName))
    {
      yield return endpointDefinition.SecurityPolicyName;
    }

    if (endpointDefinition.PreBuiltUserPolicies is not null)
    {
      foreach (string policy in endpointDefinition.PreBuiltUserPolicies)
      {
        yield return policy;
      }
    }

    if (endpointDefinition.AllowedPermissions is not null)
    {
      foreach (string permission in endpointDefinition.AllowedPermissions)
      {
        yield return permission;
      }
    }
  }

  private static void AddDocument(List<AgentSiteDocument> documents, HashSet<string> paths, string path, string rawText)
  {
    string body = StripFrontMatter(rawText);
    string title = FrontMatterName(rawText) ?? FirstHeading(body) ?? path;
    AddPrepared(documents, paths, title, path, body);
  }

  private static void AddPrepared(List<AgentSiteDocument> documents, HashSet<string> paths, string title, string path, string text)
  {
    if (!paths.Add(path))
    {
      return;
    }

    documents.Add(new AgentSiteDocument(title, path, text));
  }

  private static string? FrontMatterName(string text)
  {
    int start = OpeningFenceLength(text);
    if (start < 0)
    {
      return null;
    }

    int close = NextFence(text, start);
    if (close < 0)
    {
      return null;
    }

    foreach (string rawLine in text[start..close].Split('\n'))
    {
      string line = rawLine.TrimEnd('\r');
      if (!line.StartsWith("name:", StringComparison.Ordinal))
      {
        continue;
      }

      string value = line[5..].Trim().Trim('"').Trim('\'');
      return value.Length == 0 ? null : value;
    }

    return null;
  }

  private static string? FirstHeading(string text)
  {
    foreach (string rawLine in text.Split('\n'))
    {
      string line = rawLine.TrimEnd('\r');
      if (!line.StartsWith("# ", StringComparison.Ordinal))
      {
        continue;
      }

      string heading = line[2..].Trim();
      if (heading.Length > 0)
      {
        return heading;
      }
    }

    return null;
  }

  private static string StripFrontMatter(string text)
  {
    int start = OpeningFenceLength(text);
    if (start < 0)
    {
      return text;
    }

    int close = NextFence(text, start);
    if (close < 0)
    {
      return text;
    }

    int after = close + 3;
    if (after < text.Length && text[after] == '\r')
    {
      after++;
    }

    if (after < text.Length && text[after] == '\n')
    {
      after++;
    }

    return text[after..];
  }

  private static int OpeningFenceLength(string text)
  {
    if (text.StartsWith("---\r\n", StringComparison.Ordinal))
    {
      return 5;
    }

    if (text.StartsWith("---\n", StringComparison.Ordinal))
    {
      return 4;
    }

    return -1;
  }

  private static int NextFence(string text, int start)
  {
    int index = start;
    while (index < text.Length)
    {
      int lineEnd = text.IndexOf('\n', index, StringComparison.Ordinal);
      if (lineEnd < 0)
      {
        lineEnd = text.Length;
      }

      if (text[index..lineEnd].TrimEnd('\r') == "---")
      {
        return index;
      }

      if (lineEnd == text.Length)
      {
        return -1;
      }

      index = lineEnd + 1;
    }

    return -1;
  }
}
