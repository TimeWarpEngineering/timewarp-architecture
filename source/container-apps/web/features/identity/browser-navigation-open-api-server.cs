#region Purpose
// OpenAPI pieces the hand-written browser-navigation endpoints cannot declare through FastEndpoints.
#endregion

#region Design
// Task 458-007: sign-out, its antiforgery token, and the Entra challenge stay operations in the
// public document. They are not excluded: they are FastEndpoints, Scalar groups them under
// Identity, and an agent reading the document should see the real browser contract. Each endpoint
// declares its statuses with Produces and ClearDefaultProduces204 in Configure. FastEndpoints
// has no request DTO for them, so the query parameters, the form field, and the Location header
// come from an endpoint-scoped AddOpenApiOperationTransformer that calls these helpers.
// The form field name is AntiforgeryOptions.FormFieldName, read from the host's options, so the
// document names the field the antiforgery check reads. Mode values are EntraTicketProcessor's
// constants, the ones the handler compares against.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

internal static class BrowserNavigationOpenApi
{
  internal const string FormContentType = "application/x-www-form-urlencoded";

  internal static void AddLocation(OpenApiOperation openApiOperation, string status, string description, string? example)
  {
    ArgumentNullException.ThrowIfNull(openApiOperation);
    if (openApiOperation.Responses?.TryGetValue(status, out IOpenApiResponse? responseOpenApiResponse) != true
      || responseOpenApiResponse is not OpenApiResponse openApiResponse)
    {
      throw new InvalidOperationException
      (
        $"BrowserNavigationOpenApi: {openApiOperation.OperationId} has no {status} response to carry Location."
      );
    }

    openApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
    openApiResponse.Headers["Location"] = new OpenApiHeader
    {
      Description = description,
      Required = true,
      Schema = new OpenApiSchema { Type = JsonSchemaType.String },
      Example = example is null ? null : JsonValue.Create(example),
    };
  }

  internal static void SetAntiforgeryForm(OpenApiOperation openApiOperation, OpenApiOperationTransformerContext openApiOperationTransformerContext)
  {
    ArgumentNullException.ThrowIfNull(openApiOperation);
    ArgumentNullException.ThrowIfNull(openApiOperationTransformerContext);
    string fieldName = openApiOperationTransformerContext.ApplicationServices
      .GetRequiredService<IOptions<AntiforgeryOptions>>().Value.FormFieldName;

    openApiOperation.RequestBody = new OpenApiRequestBody
    {
      Required = true,
      Description =
        "Browser form post. " + fieldName + " is the requestToken from GET "
        + SignOutBrowserSession.AntiforgeryTokenPath + ", sent with the antiforgery cookie that request set.",
      Content = new Dictionary<string, IOpenApiMediaType>
      {
        [FormContentType] = new OpenApiMediaType
        {
          Schema = new OpenApiSchema
          {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string> { fieldName },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
              [fieldName] = new OpenApiSchema { Type = JsonSchemaType.String },
            },
          },
        },
      },
    };
  }

  internal static void AddQuery
  (
    OpenApiOperation openApiOperation,
    string name,
    string description,
    bool required,
    params string[] allowedValues
  )
  {
    ArgumentNullException.ThrowIfNull(openApiOperation);
    OpenApiSchema openApiSchema = new() { Type = JsonSchemaType.String };
    if (allowedValues.Length > 0)
    {
      openApiSchema.Enum = [.. allowedValues.Select(static value => (JsonNode)JsonValue.Create(value))];
    }

    openApiOperation.Parameters ??= [];
    openApiOperation.Parameters.Add
    (
      new OpenApiParameter
      {
        Name = name,
        In = ParameterLocation.Query,
        Required = required,
        Description = description,
        Schema = openApiSchema,
      }
    );
  }
}
