#region Purpose
// Declares every operation tag at the OpenAPI document root, with the host's description for each.
#endregion

#region Design
// Operations carry tags (generator Description.WithTags, hand-written endpoints, the discovery
// operations), but the document had no root tags array, so linters reported every tag as
// undefined and Scalar had no group descriptions. The transformer runs after the host callback,
// so operations a host transformer adds are counted. It keeps any root tag already present, adds
// one per tag in use, and fills an empty description from the host's map. Root tags are written
// in ordinal name order, so the document is stable between builds.
// The document check is registered last, with the other checks. It fails when an operation tag is
// not declared at the root, and, when the host passed tag descriptions, when a root tag has no
// description. The throw makes /openapi/{doc}.json return 500 with the tag names, so a new
// feature slice without a description fails the OpenAPI tests. A description for a tag no
// operation uses is ignored here; the web-server root-tags test reports it.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiRootTags
{
  internal static void Register(OpenApiOptions openApiOptions, IReadOnlyDictionary<string, string>? tagDescriptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer
    (
      (openApiDocument, openApiDocumentTransformerContext, cancellationToken) =>
      {
        _ = openApiDocumentTransformerContext;
        _ = cancellationToken;
        DeclareTags(openApiDocument, tagDescriptions);
        return Task.CompletedTask;
      }
    );
  }

  internal static void RegisterDocumentCheck(OpenApiOptions openApiOptions, IReadOnlyDictionary<string, string>? tagDescriptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer
    (
      (openApiDocument, openApiDocumentTransformerContext, cancellationToken) =>
      {
        _ = openApiDocumentTransformerContext;
        _ = cancellationToken;
        CheckDocument(openApiDocument, tagDescriptions is not null);
        return Task.CompletedTask;
      }
    );
  }

  internal static SortedSet<string> OperationTagNames(OpenApiDocument openApiDocument)
  {
    SortedSet<string> namesSortedSet = new(StringComparer.Ordinal);
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (KeyValuePair<HttpMethod, OpenApiOperation> operationKeyValuePair in pathKeyValuePair.Value.Operations ?? [])
      {
        foreach (OpenApiTagReference openApiTagReference in operationKeyValuePair.Value.Tags ?? new HashSet<OpenApiTagReference>())
        {
          string? name = openApiTagReference.Reference.Id ?? openApiTagReference.Name;
          if (!string.IsNullOrEmpty(name))
          {
            namesSortedSet.Add(name);
          }
        }
      }
    }

    return namesSortedSet;
  }

  private static void DeclareTags(OpenApiDocument openApiDocument, IReadOnlyDictionary<string, string>? tagDescriptions)
  {
    SortedDictionary<string, OpenApiTag> tagsSortedDictionary = new(StringComparer.Ordinal);
    foreach (OpenApiTag existingOpenApiTag in openApiDocument.Tags ?? new HashSet<OpenApiTag>())
    {
      if (!string.IsNullOrEmpty(existingOpenApiTag.Name))
      {
        tagsSortedDictionary[existingOpenApiTag.Name] = existingOpenApiTag;
      }
    }

    foreach (string name in OperationTagNames(openApiDocument))
    {
      if (!tagsSortedDictionary.ContainsKey(name))
      {
        tagsSortedDictionary[name] = new OpenApiTag { Name = name };
      }
    }

    foreach (OpenApiTag openApiTag in tagsSortedDictionary.Values)
    {
      if (string.IsNullOrWhiteSpace(openApiTag.Description)
        && tagDescriptions is not null
        && tagDescriptions.TryGetValue(openApiTag.Name!, out string? description))
      {
        openApiTag.Description = description;
      }
    }

    openApiDocument.Tags = new HashSet<OpenApiTag>(tagsSortedDictionary.Values);
  }

  private static void CheckDocument(OpenApiDocument openApiDocument, bool requireDescriptions)
  {
    HashSet<string> declared = new(StringComparer.Ordinal);
    List<string> undescribed = [];
    foreach (OpenApiTag openApiTag in openApiDocument.Tags ?? new HashSet<OpenApiTag>())
    {
      if (string.IsNullOrEmpty(openApiTag.Name))
      {
        continue;
      }

      declared.Add(openApiTag.Name);
      if (requireDescriptions && string.IsNullOrWhiteSpace(openApiTag.Description))
      {
        undescribed.Add(openApiTag.Name);
      }
    }

    var undeclared = OperationTagNames(openApiDocument).Where(name => !declared.Contains(name)).ToList();
    if (undeclared.Count > 0)
    {
      throw new InvalidOperationException
      (
        "OpenApiRootTags: these operation tags are not declared in the root tags: "
        + string.Join(", ", undeclared)
        + ". Register the transformer that adds them before OpenApiRootTags in CommonServerModule.AddOpenApi."
      );
    }

    if (undescribed.Count > 0)
    {
      throw new InvalidOperationException
      (
        "OpenApiRootTags: these tags have no description: "
        + string.Join(", ", undescribed)
        + ". Add each to the tag descriptions the host passes in OpenApiDocumentInfo."
      );
    }
  }
}
