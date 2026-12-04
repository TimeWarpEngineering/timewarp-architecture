#region Purpose
// Publishes one problem details schema, SharedProblemDetails, for every problem+json response in the OpenAPI document.
#endregion

#region Design
// Every problem body the hosts write is SharedProblemDetails: the contract union's problem arm,
// FluentValidationBehavior's validation 400, the agent bearer 401 and 403, the payment 402 and
// 503, and the Entra ceremony 400 and 403. The document names that one component.
//
// The schema transformer completes the component. It is registered before OpenApiOneOf: the
// transformers run one at a time over the whole schema tree, and the OneOf transformer replaces a
// union's members with oneOf, so a later transformer never visits the SharedProblemDetails arm. SharedProblemDetails keeps everything past
// type, title, status, detail, and instance in a JsonExtensionData dictionary, which schema export
// does not describe. The validation 400 always carries errors (member name to its messages), so
// the component declares errors, and additionalProperties {} states that other extension
// members (traceId, payment, policy) may appear.
//
// ReferenceAsync is how a transformer points a response at the component. It asks the document
// service for the schema of SharedProblemDetails, reads the component id that service assigned
// (x-schema-id, from the CreateSchemaReferenceId chain), registers the component if no
// operation has registered it yet, and returns a $ref. No transformer spells the component id.
//
// The operation transformer documents 400 on every operation whose request type has a
// registered IValidator. FluentValidationBehavior runs those validators in the mediator
// pipeline and returns the problem with status 400, so a registered validator is the condition
// for that response on the wire.
//
// The document transformer runs last. It throws when a problem+json response does not
// reference the component, directly or as the first allOf member, naming the operation and
// status. A ProducesProblem call registers MVC ProblemDetails; when every response that used it
// was rewritten to SharedProblemDetails, the unreferenced component is removed. The throw makes
// /openapi/{doc}.json return 500 with the cause, so the OpenAPI tests fail instead of the
// document carrying a second problem shape. CollectReferences and CollectOperationReferences are
// internal so OpenApiBinaryContent prunes its Stream components by the same reference walk.
#endregion

namespace TimeWarp.Foundation;

public static class OpenApiProblemDetails
{
  private const string SchemaIdKey = "x-schema-id";
  private const string ValidationStatus = "400";

  private const string ValidationDescription =
    "Validation failed. The body is application/problem+json; errors maps each invalid request member to its messages.";

  private static readonly Type[] ReplaceableProblemTypes =
  [
    typeof(Microsoft.AspNetCore.Mvc.ProblemDetails),
    typeof(HttpValidationProblemDetails)
  ];

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddSchemaTransformer(TransformSchemaAsync);
    openApiOptions.AddOperationTransformer(DocumentValidationAsync);
  }

  internal static void RegisterDocumentCheck(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer(CheckDocumentAsync);
  }

  public static async Task<IOpenApiSchema> ReferenceAsync
  (
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(openApiOperationTransformerContext);
    OpenApiDocument openApiDocument = openApiOperationTransformerContext.Document
      ?? throw new InvalidOperationException("OpenApiProblemDetails: the operation transformer context has no document.");
    OpenApiSchema openApiSchema = await openApiOperationTransformerContext
      .GetOrCreateSchemaAsync(typeof(SharedProblemDetails), parameterDescription: null, cancellationToken)
      .ConfigureAwait(false);
    string id = SchemaId(openApiSchema)
      ?? throw new InvalidOperationException
      (
        $"OpenApiProblemDetails: {typeof(SharedProblemDetails)} has no component id, so problem responses "
        + "cannot reference it. Check OpenApiOptions.CreateSchemaReferenceId."
      );
    openApiDocument.Workspace ??= new OpenApiWorkspace();
    openApiDocument.AddComponent<IOpenApiSchema>(id, openApiSchema);
    return new OpenApiSchemaReference(id, openApiDocument);
  }

  public static void SetContent(OpenApiResponse openApiResponse, IOpenApiSchema openApiSchema)
  {
    ArgumentNullException.ThrowIfNull(openApiResponse);
    ArgumentNullException.ThrowIfNull(openApiSchema);
    openApiResponse.Content ??= new Dictionary<string, IOpenApiMediaType>();
    openApiResponse.Content[SharedProblemDetailsHttp.MediaType] = new OpenApiMediaType { Schema = openApiSchema };
  }

  private static Task TransformSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    if (openApiSchemaTransformerContext.JsonTypeInfo.Type != typeof(SharedProblemDetails))
    {
      return Task.CompletedTask;
    }

    openApiSchema.Description ??=
      "RFC 9457 problem details. errors is present on a validation failure. "
      + "Other extension members, such as traceId, may appear.";
    openApiSchema.Properties ??= new Dictionary<string, IOpenApiSchema>();
    openApiSchema.Properties["errors"] = new OpenApiSchema
    {
      Type = JsonSchemaType.Object,
      Description = "Validation failures. Each key is an invalid request member; each value lists its messages.",
      AdditionalProperties = new OpenApiSchema
      {
        Type = JsonSchemaType.Array,
        Items = new OpenApiSchema { Type = JsonSchemaType.String }
      }
    };
    openApiSchema.AdditionalPropertiesAllowed = true;
    openApiSchema.AdditionalProperties = new OpenApiSchema();
    return Task.CompletedTask;
  }

  private static async Task DocumentValidationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    Type? requestType = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .FirstOrDefault()?
      .ReqDtoType;
    if (requestType is null || !HasValidator(openApiOperationTransformerContext.ApplicationServices, requestType))
    {
      return;
    }

    openApiOperation.Responses ??= new OpenApiResponses();
    OpenApiResponse openApiResponse;
    if (openApiOperation.Responses.TryGetValue(ValidationStatus, out IOpenApiResponse? existingOpenApiResponse) && existingOpenApiResponse is OpenApiResponse concreteOpenApiResponse)
    {
      openApiResponse = concreteOpenApiResponse;
    }
    else
    {
      openApiResponse = new OpenApiResponse();
      openApiOperation.Responses[ValidationStatus] = openApiResponse;
    }

    openApiResponse.Description = OpenApiBearerSecurity.AppendNote(openApiResponse.Description, ValidationDescription);
    SetContent(openApiResponse, await ReferenceAsync(openApiOperationTransformerContext, cancellationToken).ConfigureAwait(false));
  }

  private static bool HasValidator(IServiceProvider serviceProvider, Type requestType)
  {
    if (requestType.IsGenericTypeDefinition || requestType.ContainsGenericParameters)
    {
      return false;
    }

    IServiceProviderIsService? serviceProviderIsService = serviceProvider.GetService<IServiceProviderIsService>();
    return serviceProviderIsService?.IsService(typeof(IValidator<>).MakeGenericType(requestType)) == true;
  }

  private static async Task CheckDocumentAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    string? sharedId = SchemaId
    (
      await openApiDocumentTransformerContext.GetOrCreateSchemaAsync(typeof(SharedProblemDetails), parameterDescription: null, cancellationToken)
        .ConfigureAwait(false)
    );
    List<string> wrong = [];
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (KeyValuePair<HttpMethod, OpenApiOperation> operationKeyValuePair in pathKeyValuePair.Value.Operations ?? [])
      {
        foreach (KeyValuePair<string, IOpenApiResponse> responseKeyValuePair in operationKeyValuePair.Value.Responses ?? [])
        {
          foreach (KeyValuePair<string, IOpenApiMediaType> contentKeyValuePair in responseKeyValuePair.Value.Content ?? new Dictionary<string, IOpenApiMediaType>())
          {
            if (contentKeyValuePair.Key.StartsWith(SharedProblemDetailsHttp.MediaType, StringComparison.OrdinalIgnoreCase)
              && !References(contentKeyValuePair.Value.Schema, sharedId))
            {
              wrong.Add($"{operationKeyValuePair.Key} {pathKeyValuePair.Key} {responseKeyValuePair.Key}");
            }
          }
        }
      }
    }

    if (wrong.Count > 0)
    {
      throw new InvalidOperationException
      (
        $"OpenApiProblemDetails: these problem+json responses do not reference {sharedId ?? nameof(SharedProblemDetails)}: "
        + string.Join(", ", wrong)
        + ". Declare the response as Produces<SharedProblemDetails>(status, \"application/problem+json\") "
        + "or set its schema with OpenApiProblemDetails.ReferenceAsync."
      );
    }

    await RemoveUnreferencedProblemComponentsAsync(openApiDocument, openApiDocumentTransformerContext, cancellationToken).ConfigureAwait(false);
  }

  private static async Task RemoveUnreferencedProblemComponentsAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    IDictionary<string, IOpenApiSchema>? components = openApiDocument.Components?.Schemas;
    if (components is null || components.Count == 0)
    {
      return;
    }

    HashSet<string> referenced = new(StringComparer.Ordinal);
    foreach (KeyValuePair<string, IOpenApiSchema> componentKeyValuePair in components)
    {
      CollectReferences(componentKeyValuePair.Value, referenced, componentKeyValuePair.Key);
    }

    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (OpenApiOperation openApiOperation in pathKeyValuePair.Value.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
      {
        CollectOperationReferences(openApiOperation, referenced);
      }
    }

    foreach (Type problemType in ReplaceableProblemTypes)
    {
      string? id = SchemaId
      (
        await openApiDocumentTransformerContext.GetOrCreateSchemaAsync(problemType, parameterDescription: null, cancellationToken).ConfigureAwait(false)
      );
      if (id is not null && !referenced.Contains(id))
      {
        components.Remove(id);
      }
    }
  }

  internal static void CollectOperationReferences(OpenApiOperation openApiOperation, HashSet<string> referenced)
  {
    foreach (IOpenApiParameter openApiParameter in openApiOperation.Parameters ?? [])
    {
      CollectReferences(openApiParameter.Schema, referenced, selfId: null);
    }

    foreach (IOpenApiMediaType openApiMediaType in openApiOperation.RequestBody?.Content?.Values ?? [])
    {
      CollectReferences(openApiMediaType.Schema, referenced, selfId: null);
    }

    foreach (IOpenApiResponse openApiResponse in openApiOperation.Responses?.Values ?? Enumerable.Empty<IOpenApiResponse>())
    {
      foreach (IOpenApiMediaType mediaTypeOpenApiMediaType in openApiResponse.Content?.Values ?? [])
      {
        CollectReferences(mediaTypeOpenApiMediaType.Schema, referenced, selfId: null);
      }

      foreach (IOpenApiHeader openApiHeader in openApiResponse.Headers?.Values ?? [])
      {
        CollectReferences(openApiHeader.Schema, referenced, selfId: null);
      }
    }
  }

  internal static void CollectReferences(IOpenApiSchema? openApiSchema, HashSet<string> referenced, string? selfId)
  {
    if (openApiSchema is OpenApiSchemaReference openApiSchemaReference)
    {
      string? id = openApiSchemaReference.Reference.Id;
      if (id is not null && !string.Equals(id, selfId, StringComparison.Ordinal))
      {
        referenced.Add(id);
      }

      return;
    }

    if (openApiSchema is not OpenApiSchema concreteOpenApiSchema)
    {
      return;
    }

    IEnumerable<IOpenApiSchema?> children =
    [
      .. concreteOpenApiSchema.Properties?.Values ?? [],
      .. concreteOpenApiSchema.AllOf ?? [],
      .. concreteOpenApiSchema.OneOf ?? [],
      .. concreteOpenApiSchema.AnyOf ?? [],
      concreteOpenApiSchema.Items,
      concreteOpenApiSchema.AdditionalProperties,
      concreteOpenApiSchema.Not
    ];
    foreach (IOpenApiSchema? childOpenApiSchema in children)
    {
      CollectReferences(childOpenApiSchema, referenced, selfId);
    }
  }

  private static bool References(IOpenApiSchema? openApiSchema, string? sharedId) =>
    openApiSchema switch
    {
      OpenApiSchemaReference openApiSchemaReference => sharedId is not null
        && string.Equals(openApiSchemaReference.Reference.Id, sharedId, StringComparison.Ordinal),
      OpenApiSchema { AllOf: [IOpenApiSchema firstOpenApiSchema, ..] } => References(firstOpenApiSchema, sharedId),
      _ => false
    };

  private static string? SchemaId(OpenApiSchema openApiSchema) =>
    openApiSchema.Metadata is not null
      && openApiSchema.Metadata.TryGetValue(SchemaIdKey, out object? value)
      && value is string id
      && !string.IsNullOrEmpty(id)
      ? id
      : null;
}
