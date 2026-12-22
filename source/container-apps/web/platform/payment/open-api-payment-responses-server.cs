#region Purpose
// Documents HTTP 402, 503, and the x402 request and settlement headers on the tip jar, the metered
// capability, and agentic checkout complete, and states that free routes never return 402.
#endregion

#region Design
// FastEndpoints infers the success body, so the document otherwise shows only 200.
// 402 and 503 are SharedProblemDetails plus, on 402 only, the PAYMENT-REQUIRED header. Each body
// schema is allOf: a $ref to the one SharedProblemDetails component (OpenApiProblemDetails), then
// the extension members the payment gate adds (payment, reason or error and ok, tip on the tip jar).
// That header is base64 x402 v2 JSON (x402Version, accepts, resource), so the header schema
// carries contentEncoding base64 and the decoded object as contentSchema.
// Each paid operation also lists the optional request header PAYMENT-SIGNATURE (the client's
// signed x402 payload) and the optional PAYMENT-RESPONSE header on 200 (the settlement result,
// present when an x402 payment settled), both named from PaymentHeaders.
// Routes come from the contract RouteTemplate constants. The bare /api alias is a rewrite
// onto the tip jar. OpenApiDiscoveryCoverage copies the tip operations' responses and
// parameters onto it after these operation transformers run, so it carries the same 402 and 503.
// Free and discovery operations are left without
// 402 or 503. Challenge resource.url is TipOptions.Resource or MeteredCapabilityOptions.Resource,
// read from the host services, not a second copy of the route.
// info.description gets the payment note as its own paragraph. The "documented only on" list is
// read from the finished document (every operation with a 402), and every other operation with a
// 503 (GET /api/health is Unhealthy) is named as a non-payment 503, so the note cannot drift from
// the operations. This document transformer runs after OpenApiDiscoveryCoverage's, which adds the
// alias and health operations.
// Checkout complete (task 575-008) is paid per session: its challenge resource is that session's
// complete path, so the document names the route template, not an options value. The route
// route parameter constraints are dropped on both sides before the case-insensitive compare.
// Metered calls still require bearer scope demo:invoke. That scope authorizes the attempt;
// payment is separate, and a 200 debits the ledger.
// MPP discovery (task 575-007): OpenApiMppPaymentInfo adds x-payment-info and the MPP headers to
// each paid operation after this transformer has declared its 402. Its document transformer
// (task 612) is registered after DescribeFreeRoutesAsync, so it runs last and reorders paths.
#endregion

namespace TimeWarp.Architecture.Payment;

internal static class OpenApiPaymentResponses
{
  private static readonly string TipRoute = Normalize(Features.Tip.SubmitTip.Query.RouteTemplate);
  private static readonly string MeteredRoute = Normalize(Features.MeteredCapability.InvokeMeteredCapability.Query.RouteTemplate);
  private static readonly string CheckoutCompleteRoute = WithoutConstraints(Normalize(Features.AgenticCheckout.CompleteCheckoutSession.Command.RouteTemplate));

  internal const string PaymentHeading = "## Payment";

  private const string SignatureDescription =
    "x402 v2 signed payment payload, base64-encoded JSON. Optional: send it to pay for this call "
    + "after a 402 challenge. A rejected signature returns 402 again.";

  private const string SettlementDescription =
    "x402 v2 settlement result, base64-encoded JSON. Present when an x402 payment settled for this call.";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    string postRoute = Normalize(Features.Tip.SubmitTipPost.Command.RouteTemplate);
    if (!string.Equals(TipRoute, postRoute, StringComparison.Ordinal))
    {
      throw new InvalidOperationException("Tip GET and POST must share one route so the OpenAPI payment responses stay on both verbs.");
    }

    openApiOptions.AddDocumentTransformer(DescribeFreeRoutesAsync);
    openApiOptions.AddOperationTransformer(DocumentPaidOperationAsync);
    OpenApiMppPaymentInfo.Register(openApiOptions);
  }

  private static Task DescribeFreeRoutesAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = openApiDocumentTransformerContext;
    _ = cancellationToken;
    openApiDocument.Info ??= new OpenApiInfo();
    string? existing = openApiDocument.Info.Description;
    if (existing?.Contains(PaymentHeading, StringComparison.Ordinal) == true)
    {
      return Task.CompletedTask;
    }

    string note = PaymentNote(openApiDocument);
    openApiDocument.Info.Description = string.IsNullOrWhiteSpace(existing)
      ? note
      : existing.TrimEnd() + "\n\n" + note;
    return Task.CompletedTask;
  }

  private static string PaymentNote(OpenApiDocument openApiDocument)
  {
    List<string> paid = [];
    List<string> otherUnavailable = [];
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      if (pathKeyValuePair.Value.Operations is null)
      {
        continue;
      }

      foreach (KeyValuePair<HttpMethod, OpenApiOperation> operationKeyValuePair in pathKeyValuePair.Value.Operations)
      {
        OpenApiResponses? openApiResponses = operationKeyValuePair.Value.Responses;
        string name = "`" + operationKeyValuePair.Key.Method.ToUpperInvariant() + " " + pathKeyValuePair.Key + "`";
        if (openApiResponses?.ContainsKey("402") == true)
        {
          paid.Add(name);
        }
        else if (openApiResponses?.ContainsKey("503") == true)
        {
          otherUnavailable.Add(name);
        }
      }
    }

    string note =
      PaymentHeading + "\n\n"
      + "Free and discovery operations never return HTTP 402. "
      + "HTTP 402 and the payment HTTP 503 are documented only on " + JoinNames(paid) + ". "
      + "This document, health, identity ceremonies, and other free routes are not payment challenges. "
      + "The bare /api path is a discovery alias of the tip jar and carries the tip jar's responses. "
      + "Disabled or misconfigured payment returns 503 on those paid routes and does not return 402. "
      + "A paid call may send " + PaymentHeaders.PaymentSignature + " and a settled 200 carries "
      + PaymentHeaders.PaymentResponse + ". "
      + "An operation with " + OpenApiMppPaymentInfo.PaymentInfoExtension + " also offers the Machine Payment Protocol: its 402 carries "
      + MppHeaders.WwwAuthenticate + ": Payment, and a paid 200 carries " + MppHeaders.PaymentReceipt + ".";
    if (otherUnavailable.Count > 0)
    {
      note += " The 503 on " + JoinNames(otherUnavailable)
        + " is that route's own status (such as Unhealthy), not a payment response.";
    }

    return note;
  }

  private static string JoinNames(List<string> names) =>
    names.Count switch
    {
      0 => "no operation",
      1 => names[0],
      _ => string.Join(", ", names[..^1]) + " and " + names[^1],
    };

  private static async Task DocumentPaidOperationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    string path = Normalize(openApiOperationTransformerContext.Description.RelativePath);
    string? method = openApiOperationTransformerContext.Description.HttpMethod;
    bool tip = IsTip(path, method);
    bool checkout = IsCheckoutComplete(path, method);
    if (!tip && !checkout && !IsMetered(path, method))
    {
      return;
    }

    IOpenApiSchema problemOpenApiSchema = await OpenApiProblemDetails.ReferenceAsync(openApiOperationTransformerContext, cancellationToken).ConfigureAwait(false);
    IServiceProvider serviceProvider = openApiOperationTransformerContext.ApplicationServices;
    if (checkout)
    {
      DocumentCheckoutComplete(openApiOperation, "/" + CheckoutCompleteRoute, problemOpenApiSchema);
    }
    else if (tip)
    {
      DocumentTip(openApiOperation, ReadTipResource(serviceProvider), problemOpenApiSchema);
    }
    else
    {
      DocumentMetered(openApiOperation, ReadMeteredResource(serviceProvider), problemOpenApiSchema);
    }

    OpenApiMppPaymentInfo.Document(openApiOperation, serviceProvider, tip, checkout, "/" + CheckoutCompleteRoute);
  }

  private static bool IsTip(string path, string? method) =>
    string.Equals(path, TipRoute, StringComparison.OrdinalIgnoreCase)
    && (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase)
      || string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase));

  private static bool IsMetered(string path, string? method) =>
    string.Equals(path, MeteredRoute, StringComparison.OrdinalIgnoreCase)
    && string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase);

  private static bool IsCheckoutComplete(string path, string? method) =>
    string.Equals(WithoutConstraints(path), CheckoutCompleteRoute, StringComparison.OrdinalIgnoreCase)
    && string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);

  private static string WithoutConstraints(string path) =>
    string.Join('/', path.Split('/').Select(static segment => segment.StartsWith('{', StringComparison.Ordinal) && segment.Contains(':', StringComparison.Ordinal) ? segment[..segment.IndexOf(':', StringComparison.Ordinal)] + "}" : segment));

  private static void DocumentCheckoutComplete(OpenApiOperation openApiOperation, string resource, IOpenApiSchema problemOpenApiSchema)
  {
    openApiOperation.Description = AppendNote
    (
      openApiOperation.Description,
      "Agentic checkout. Anonymous: the x402 payment for the session total authorizes the call; a cart with a "
      + "metered-API credit pack also needs the agent's bearer (401 without it). "
      + "Unpaid returns 402 with PAYMENT-REQUIRED. "
      + "Disabled or misconfigured payment returns 503 and does not return 402. "
      + "Free and discovery routes never return 402."
    );
    DocumentPaymentHeaders(openApiOperation);
    DocumentPaymentRequired(openApiOperation, resource, problemOpenApiSchema, includeTip: false);
    DocumentUnavailable(openApiOperation, problemOpenApiSchema, includeTip: false);
  }

  private static void DocumentTip(OpenApiOperation openApiOperation, string resource, IOpenApiSchema problemOpenApiSchema)
  {
    openApiOperation.Description = AppendNote
    (
      openApiOperation.Description,
      "Voluntary tip jar. Anonymous: no bearer. "
      + "Enabled unpaid payment returns 402 with PAYMENT-REQUIRED. "
      + "Disabled or misconfigured payment returns 503 and does not return 402. "
      + "Free and discovery routes never return 402. "
      + "Challenge resource.url is " + resource + ", including when the caller used the /api discovery alias."
    );
    DocumentPaymentHeaders(openApiOperation);
    DocumentPaymentRequired(openApiOperation, resource, problemOpenApiSchema, includeTip: true);
    DocumentUnavailable(openApiOperation, problemOpenApiSchema, includeTip: true);
  }

  private static void DocumentMetered(OpenApiOperation openApiOperation, string resource, IOpenApiSchema problemOpenApiSchema)
  {
    openApiOperation.Description = AppendNote
    (
      openApiOperation.Description,
      "Requires bearer scope " + AgentScopes.DemoInvoke + ". "
      + "The scope authorizes the attempt. Payment is separate: "
      + "402 with PAYMENT-REQUIRED when unpaid, or 200 with a ledger debit when credit or settlement covers the call. "
      + "Disabled or misconfigured payment returns 503 and does not return 402. "
      + "Free and discovery routes never return 402."
    );
    NoteSuccessDebit(openApiOperation);
    DocumentPaymentHeaders(openApiOperation);
    DocumentPaymentRequired(openApiOperation, resource, problemOpenApiSchema, includeTip: false);
    DocumentUnavailable(openApiOperation, problemOpenApiSchema, includeTip: false);
  }

  private static void NoteSuccessDebit(OpenApiOperation openApiOperation)
  {
    const string note =
      "Success debits the ledger. The body includes balanceAfter and fundingSource. "
      + "Prepaid credit or a settled x402 payment produces 200 instead of 402.";

    openApiOperation.Responses ??= new OpenApiResponses();
    if (openApiOperation.Responses.TryGetValue("200", out IOpenApiResponse? existingOpenApiResponse) && existingOpenApiResponse is OpenApiResponse successOpenApiResponse)
    {
      successOpenApiResponse.Description = AppendNote(successOpenApiResponse.Description, note);
      return;
    }

    openApiOperation.Responses["200"] = new OpenApiResponse { Description = note };
  }

  private static void DocumentPaymentHeaders(OpenApiOperation openApiOperation)
  {
    openApiOperation.Parameters ??= [];
    bool hasSignature = openApiOperation.Parameters.Any
    (
      static openApiParameter => openApiParameter.In == ParameterLocation.Header
        && string.Equals(openApiParameter.Name, PaymentHeaders.PaymentSignature, StringComparison.OrdinalIgnoreCase)
    );
    if (!hasSignature)
    {
      openApiOperation.Parameters.Add
      (
        new OpenApiParameter
        {
          Name = PaymentHeaders.PaymentSignature,
          In = ParameterLocation.Header,
          Required = false,
          Description = SignatureDescription,
          Schema = Base64JsonSchema(),
        }
      );
    }

    openApiOperation.Responses ??= new OpenApiResponses();
    if (!openApiOperation.Responses.TryGetValue("200", out IOpenApiResponse? existingOpenApiResponse) || existingOpenApiResponse is not OpenApiResponse successOpenApiResponse)
    {
      successOpenApiResponse = new OpenApiResponse { Description = "Success." };
      openApiOperation.Responses["200"] = successOpenApiResponse;
    }

    successOpenApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
    if (!successOpenApiResponse.Headers.ContainsKey(PaymentHeaders.PaymentResponse))
    {
      successOpenApiResponse.Headers[PaymentHeaders.PaymentResponse] = new OpenApiHeader
      {
        Required = false,
        Description = SettlementDescription,
        Schema = Base64JsonSchema(),
      };
    }
  }

  private static OpenApiSchema Base64JsonSchema() =>
    new()
    {
      Type = JsonSchemaType.String,
      ContentEncoding = "base64",
      ContentMediaType = "application/json",
    };

  private static void DocumentPaymentRequired(OpenApiOperation openApiOperation, string resource, IOpenApiSchema problemOpenApiSchema, bool includeTip)
  {
    string description =
      "Payment is enabled and the call is unpaid or the payment signature was rejected. "
      + "The body is application/problem+json. "
      + "The PAYMENT-REQUIRED header is an x402 v2 challenge: base64 JSON with x402Version, "
      + "accepts (scheme, network, payTo, price), and resource.url. "
      + "Challenge resource.url is " + resource + ".";

    OpenApiResponse openApiResponse = EnsureResponse(openApiOperation, "402", description);
    OpenApiProblemDetails.SetContent(openApiResponse, PaymentRequiredSchema(problemOpenApiSchema, includeTip));

    openApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
    if (openApiResponse.Headers.TryGetValue(PaymentHeaders.PaymentRequired, out IOpenApiHeader? existingOpenApiHeader) && existingOpenApiHeader is OpenApiHeader openApiHeader)
    {
      openApiHeader.Required = true;
      openApiHeader.Description = AppendNote(openApiHeader.Description, ChallengeHeaderDescription);
      openApiHeader.Schema ??= ChallengeHeaderSchema();
      return;
    }

    openApiResponse.Headers[PaymentHeaders.PaymentRequired] = new OpenApiHeader
    {
      Required = true,
      Description = ChallengeHeaderDescription,
      Schema = ChallengeHeaderSchema(),
    };
  }

  private const string ChallengeHeaderDescription =
    "x402 v2 challenge. Base64-encoded JSON with x402Version, accepts (scheme, network, payTo, price), and resource.url.";

  private static OpenApiSchema ChallengeHeaderSchema() =>
    new()
    {
      Type = JsonSchemaType.String,
      ContentEncoding = "base64",
      ContentMediaType = "application/json",
      ContentSchema = new OpenApiSchema
      {
        Type = JsonSchemaType.Object,
        Description = "Decoded x402 v2 payment requirements.",
        Properties = new Dictionary<string, IOpenApiSchema>
        {
          ["x402Version"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
          ["accepts"] = new OpenApiSchema
          {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema
            {
              Type = JsonSchemaType.Object,
              Properties = new Dictionary<string, IOpenApiSchema>
              {
                ["scheme"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["network"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["payTo"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["price"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["description"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["mimeType"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["asset"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["maxTimeoutSeconds"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
              },
            },
          },
          ["resource"] = new OpenApiSchema
          {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
              ["url"] = new OpenApiSchema { Type = JsonSchemaType.String },
              ["description"] = new OpenApiSchema { Type = JsonSchemaType.String },
            },
          },
        },
      },
    };

  private static void DocumentUnavailable(OpenApiOperation openApiOperation, IOpenApiSchema problemOpenApiSchema, bool includeTip)
  {
    const string description =
      "Payment is disabled or misconfigured. The body is application/problem+json (error, payment, ok). "
      + "This response is not a 402 and carries no PAYMENT-REQUIRED header. "
      + "Free and discovery routes never return 402.";

    OpenApiResponse openApiResponse = EnsureResponse(openApiOperation, "503", description);
    OpenApiProblemDetails.SetContent(openApiResponse, UnavailableSchema(problemOpenApiSchema, includeTip));
  }

  private static OpenApiSchema PaymentRequiredSchema(IOpenApiSchema problemOpenApiSchema, bool includeTip)
  {
    Dictionary<string, IOpenApiSchema> members = new()
    {
      ["payment"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
      ["reason"] = new OpenApiSchema { Type = JsonSchemaType.String },
    };
    return WithMembers(problemOpenApiSchema, members, includeTip);
  }

  private static OpenApiSchema UnavailableSchema(IOpenApiSchema problemOpenApiSchema, bool includeTip)
  {
    Dictionary<string, IOpenApiSchema> members = new()
    {
      ["payment"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
      ["error"] = new OpenApiSchema { Type = JsonSchemaType.String },
      ["ok"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
    };
    return WithMembers(problemOpenApiSchema, members, includeTip);
  }

  private static OpenApiSchema WithMembers(IOpenApiSchema problemOpenApiSchema, Dictionary<string, IOpenApiSchema> members, bool includeTip)
  {
    if (includeTip)
    {
      members["tip"] = new OpenApiSchema { Type = JsonSchemaType.Boolean };
    }

    return new OpenApiSchema
    {
      AllOf =
      [
        problemOpenApiSchema,
        new OpenApiSchema { Type = JsonSchemaType.Object, Properties = members },
      ],
    };
  }

  private static OpenApiResponse EnsureResponse(OpenApiOperation openApiOperation, string statusCode, string description)
  {
    openApiOperation.Responses ??= new OpenApiResponses();
    OpenApiResponse openApiResponse;
    if (openApiOperation.Responses.TryGetValue(statusCode, out IOpenApiResponse? existingOpenApiResponse) && existingOpenApiResponse is OpenApiResponse concreteOpenApiResponse)
    {
      openApiResponse = concreteOpenApiResponse;
    }
    else
    {
      openApiResponse = new OpenApiResponse();
      openApiOperation.Responses[statusCode] = openApiResponse;
    }

    openApiResponse.Description = AppendNote(openApiResponse.Description, description);
    return openApiResponse;
  }

  private static string Normalize(string? path)
  {
    if (string.IsNullOrWhiteSpace(path))
    {
      return string.Empty;
    }

    return path.Trim().TrimStart('/');
  }

  private static string ReadTipResource(IServiceProvider serviceProvider) =>
    serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value.Resource;

  private static string ReadMeteredResource(IServiceProvider serviceProvider) =>
    serviceProvider.GetRequiredService<IOptions<MeteredCapabilityOptions>>().Value.Resource;

  private static string AppendNote(string? existing, string note)
  {
    if (string.IsNullOrEmpty(existing))
    {
      return note;
    }

    if (existing.Contains(note, StringComparison.Ordinal))
    {
      return existing;
    }

    return existing.TrimEnd() + " " + note;
  }
}
