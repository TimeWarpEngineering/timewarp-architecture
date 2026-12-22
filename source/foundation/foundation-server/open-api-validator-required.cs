#region Purpose
// Publishes the request members a validator rejects when omitted as required in the OpenAPI document.
#endregion

#region Design
// FluentValidationBehavior runs every registered IValidator<TRequest> before the handler, so the
// validator is the source of truth for which request members a caller must send. Schema export
// cannot see validator rules, so a command published every member as optional, and generated
// clients treated names, signatures, and keys as optional. A hand-written [Required] would be a
// second copy of the rule that can drift, so this file derives required from the same validators.
//
// A member is required when an unconditional NotEmpty or NotNull rule in the default rule set
// rejects the value an omitted member deserializes to. Omission leaves the default the type's
// constructor sets (JsonTypeInfo.CreateObject), so List<Guid> Ids = [] with NotNull is optional
// and string Name = null! with NotEmpty is required. NotNull on a non-nullable value type never
// fails, so it never makes a member required. Excluded: rules or components with When/Unless,
// RuleForEach (it checks the elements, not the member), rule sets other than default, and nested
// paths (Address.Street), which belong to the nested type's own schema. The member comes from
// the rule's lambda (x => x.Name), not IValidationRule.PropertyName: FastEndpoints sets
// FluentValidation's global PropertyNameResolver, which camel-cases that name. A self rule
// (RuleFor(x => x).SetValidator(...)) and Include(...) apply a child validator to the same
// object, so their rules are read too; the child comes from DI or its public parameterless
// constructor, and a child that has neither is skipped rather than failing the document.
//
// Only mediator requests (IRequest, IRequest<T>) with a registered IValidator<T> are read. Validators are
// scoped (AddValidatorsFromAssemblyContaining), so each read uses its own scope. The schema
// transformer adds required to the request body schema. The operation transformer marks the
// matching query and header parameters required (GET and DELETE members are parameters), and
// stores the required names in the operation's Metadata, which is not serialized. It is
// registered after OpenApiDeleteRequestBody so the DELETE query parameters exist.
//
// The document check runs last, after the host callback. For each operation it reads the stored
// names and throws when one of them is a body property missing from required, or a parameter not
// marked required. The throw makes /openapi/{doc}.json fail with the operation and member named,
// so a later transformer that replaces a request schema cannot silently drop the rule.
// RejectsOmission: No default instance to read: an omitted reference or Nullable<T> member is null.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiValidatorRequired
{
  private const string MetadataKey = "timewarp-validator-required";
  private const string DefaultRuleSet = "default";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddSchemaTransformer(TransformSchemaAsync);
    openApiOptions.AddOperationTransformer(TransformOperationAsync);
  }

  internal static void RegisterDocumentCheck(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer(CheckDocumentAsync);
  }

  internal static IReadOnlyList<string> RequiredMembers(IServiceProvider serviceProvider, JsonTypeInfo jsonTypeInfo)
  {
    ArgumentNullException.ThrowIfNull(serviceProvider);
    ArgumentNullException.ThrowIfNull(jsonTypeInfo);
    Type type = jsonTypeInfo.Type;
    if (!IsMediatorRequest(type) || type.IsAbstract || type.ContainsGenericParameters)
    {
      return [];
    }

    Type validatorType = typeof(IValidator<>).MakeGenericType(type);
    if (serviceProvider.GetService<IServiceProviderIsService>()?.IsService(validatorType) != true)
    {
      return [];
    }

    Dictionary<string, bool> rules = new(StringComparer.Ordinal);
    using (IServiceScope serviceScope = serviceProvider.CreateScope())
    {
      HashSet<Type> visited = [];
      foreach (object? validator in serviceScope.ServiceProvider.GetServices(validatorType))
      {
        if (validator is IEnumerable<IValidationRule> validationRules)
        {
          Collect(validationRules, serviceScope.ServiceProvider, rules, visited);
        }
      }
    }

    if (rules.Count == 0)
    {
      return [];
    }

    object? defaults = jsonTypeInfo.CreateObject?.Invoke();
    List<string> required = [];
    foreach (JsonPropertyInfo jsonPropertyInfo in jsonTypeInfo.Properties)
    {
      if (jsonPropertyInfo.AttributeProvider is MemberInfo memberInfo
        && rules.TryGetValue(memberInfo.Name, out bool rejectsEmpty)
        && RejectsOmission(jsonPropertyInfo, defaults, rejectsEmpty))
      {
        required.Add(jsonPropertyInfo.Name);
      }
    }

    return required;
  }

  private static void Collect
  (
    IEnumerable<IValidationRule> validationRules,
    IServiceProvider serviceProvider,
    Dictionary<string, bool> rules,
    HashSet<Type> visited
  )
  {
    foreach (IValidationRule validationRule in validationRules)
    {
      if (validationRule.HasCondition || validationRule.HasAsyncCondition || !InDefaultRuleSet(validationRule) || IsCollectionRule(validationRule))
      {
        continue;
      }

      Expression? bodyExpression = Unwrap(validationRule.Expression?.Body);
      bool self = bodyExpression is null or ParameterExpression;
      string? memberName = bodyExpression is MemberExpression { Expression: ParameterExpression } accessMemberExpression ? accessMemberExpression.Member.Name : null;
      if (!self && memberName is null)
      {
        continue;
      }

      foreach (IRuleComponent ruleComponent in validationRule.Components)
      {
        if (ruleComponent.HasCondition || ruleComponent.HasAsyncCondition)
        {
          continue;
        }

        switch (ruleComponent.Validator)
        {
          case INotEmptyValidator when memberName is not null:
            rules[memberName] = true;
            break;
          case INotNullValidator when memberName is not null:
            rules.TryAdd(memberName, false);
            break;
          case IChildValidatorAdaptor childValidatorAdaptor when self && visited.Add(childValidatorAdaptor.ValidatorType):
            if (ChildValidator(serviceProvider, childValidatorAdaptor.ValidatorType) is IEnumerable<IValidationRule> childRules)
            {
              Collect(childRules, serviceProvider, rules, visited);
            }

            break;
        }
      }
    }
  }

  private static Expression? Unwrap(Expression? expression)
  {
    while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } conversionUnaryExpression)
    {
      expression = conversionUnaryExpression.Operand;
    }

    return expression;
  }

  private static object? ChildValidator(IServiceProvider serviceProvider, Type validatorType)
  {
    if (validatorType.IsAbstract || validatorType.IsInterface || validatorType.ContainsGenericParameters)
    {
      return null;
    }

    return serviceProvider.GetService(validatorType)
      ?? (validatorType.GetConstructor(Type.EmptyTypes) is null ? null : Activator.CreateInstance(validatorType));
  }

  private static bool IsMediatorRequest(Type type) =>
    typeof(TimeWarp.Mediator.IRequest).IsAssignableFrom(type)
      || type.GetInterfaces()
        .Any(static contractType => contractType.IsGenericType && contractType.GetGenericTypeDefinition() == typeof(TimeWarp.Mediator.IRequest<>));

  private static bool InDefaultRuleSet(IValidationRule validationRule) =>
    validationRule.RuleSets is null
      || validationRule.RuleSets.Length == 0
      || validationRule.RuleSets.Contains(DefaultRuleSet, StringComparer.OrdinalIgnoreCase);

  private static bool IsCollectionRule(IValidationRule validationRule) =>
    validationRule.GetType().GetInterfaces()
      .Any(static contractType => contractType.IsGenericType && contractType.GetGenericTypeDefinition() == typeof(ICollectionRule<,>));

  private static bool RejectsOmission(JsonPropertyInfo jsonPropertyInfo, object? defaults, bool rejectsEmpty)
  {
    if (defaults is null || jsonPropertyInfo.Get is null)
    {
      return rejectsEmpty || !jsonPropertyInfo.PropertyType.IsValueType || Nullable.GetUnderlyingType(jsonPropertyInfo.PropertyType) is not null;
    }

    object? value = jsonPropertyInfo.Get(defaults);
    return value is null || (rejectsEmpty && IsEmpty(value));
  }

  private static bool IsEmpty(object value) =>
    value switch
    {
      string text => string.IsNullOrWhiteSpace(text),
      ICollection collection => collection.Count == 0,
      IEnumerable sequence => !sequence.GetEnumerator().MoveNext(),
      _ => value.GetType().IsValueType && value.Equals(Activator.CreateInstance(value.GetType()))
    };

  private static Task TransformSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    IReadOnlyList<string> required = RequiredMembers(openApiSchemaTransformerContext.ApplicationServices, openApiSchemaTransformerContext.JsonTypeInfo);
    foreach (string name in required)
    {
      if (openApiSchema.Properties?.ContainsKey(name) == true)
      {
        openApiSchema.Required ??= new HashSet<string>(StringComparer.Ordinal);
        openApiSchema.Required.Add(name);
      }
    }

    return Task.CompletedTask;
  }

  private static Task TransformOperationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    Type? requestType = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .FirstOrDefault()?
      .ReqDtoType;
    if (requestType is not { ContainsGenericParameters: false })
    {
      return Task.CompletedTask;
    }

    JsonSerializerOptions jsonSerializerOptions =
      openApiOperationTransformerContext.ApplicationServices.GetService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>()?.Value.SerializerOptions
      ?? JsonSerializerOptions.Web;
    if (!jsonSerializerOptions.TryGetTypeInfo(requestType, out JsonTypeInfo? jsonTypeInfo))
    {
      return Task.CompletedTask;
    }

    IReadOnlyList<string> required = RequiredMembers(openApiOperationTransformerContext.ApplicationServices, jsonTypeInfo);
    if (required.Count == 0)
    {
      return Task.CompletedTask;
    }

    openApiOperation.Metadata ??= new Dictionary<string, object>(StringComparer.Ordinal);
    openApiOperation.Metadata[MetadataKey] = required;
    foreach (IOpenApiParameter openApiParameter in openApiOperation.Parameters ?? [])
    {
      if (openApiParameter is OpenApiParameter { In: ParameterLocation.Query or ParameterLocation.Header } concreteOpenApiParameter
        && required.Contains(concreteOpenApiParameter.Name, StringComparer.OrdinalIgnoreCase))
      {
        concreteOpenApiParameter.Required = true;
      }
    }

    return Task.CompletedTask;
  }

  private static Task CheckDocumentAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = openApiDocumentTransformerContext;
    _ = cancellationToken;
    List<string> wrong = [];
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (KeyValuePair<HttpMethod, OpenApiOperation> operationKeyValuePair in pathKeyValuePair.Value.Operations ?? [])
      {
        if (operationKeyValuePair.Value.Metadata?.TryGetValue(MetadataKey, out object? value) != true
          || value is not IReadOnlyList<string> required)
        {
          continue;
        }

        List<IOpenApiSchema> bodies = [.. BodySchemas(openApiDocument, operationKeyValuePair.Value)];
        foreach (string name in required)
        {
          if (!IsPublishedRequired(operationKeyValuePair.Value, bodies, name))
          {
            wrong.Add($"{operationKeyValuePair.Key} {pathKeyValuePair.Key} {name}");
          }
        }
      }
    }

    if (wrong.Count > 0)
    {
      throw new InvalidOperationException
      (
        "OpenApiValidatorRequired: these request members have an unconditional NotEmpty or NotNull rule "
        + "but are not required in the document: "
        + string.Join(", ", wrong)
        + ". A transformer that replaces a request schema or parameter must keep required."
      );
    }

    return Task.CompletedTask;
  }

  private static bool IsPublishedRequired(OpenApiOperation openApiOperation, List<IOpenApiSchema> bodies, string name)
  {
    bool inBody = false;
    foreach (IOpenApiSchema bodyOpenApiSchema in bodies)
    {
      if (bodyOpenApiSchema.Properties?.ContainsKey(name) == true)
      {
        inBody = true;
        if (bodyOpenApiSchema.Required?.Contains(name) != true)
        {
          return false;
        }
      }
    }

    IOpenApiParameter? openApiParameter = (openApiOperation.Parameters ?? [])
      .FirstOrDefault(openApiParameter => string.Equals(openApiParameter.Name, name, StringComparison.OrdinalIgnoreCase));
    return openApiParameter?.Required != false || inBody;
  }

  private static IEnumerable<IOpenApiSchema> BodySchemas(OpenApiDocument openApiDocument, OpenApiOperation openApiOperation)
  {
    foreach (IOpenApiMediaType openApiMediaType in openApiOperation.RequestBody?.Content?.Values ?? [])
    {
      IOpenApiSchema? openApiSchema = openApiMediaType.Schema;
      if (openApiSchema is OpenApiSchemaReference openApiSchemaReference
        && openApiSchemaReference.Reference.Id is string id
        && openApiDocument.Components?.Schemas?.TryGetValue(id, out IOpenApiSchema? componentOpenApiSchema) == true)
      {
        openApiSchema = componentOpenApiSchema;
      }

      if (openApiSchema is not null)
      {
        yield return openApiSchema;
      }
    }
  }
}
