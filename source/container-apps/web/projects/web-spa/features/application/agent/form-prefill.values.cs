#region Purpose
// Turns prefill arguments into a stored draft and copies that draft onto a working form.
#endregion

#region Design
// Only supplied properties are stored, so an omitted bool is not false. Unknown keys are
// ignored when at least one key matches. No match, including an empty object, is not a draft:
// the caller stores nothing and the error lists the accepted keys. Explicit null is kept
// only for a nullable property. Canonical JSON for a field
// is the contract serializer, so a later edit hides the agent mark.
// ArgumentsMustBeObjectError and NoFieldMatchedPrefix are the sentences AskDiagnostics
// codes as NotObject and NoMatch, so the two cannot drift apart.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class FormPrefill
{
  private static readonly JsonSerializerOptions IndentedJsonSerializerOptions =
    new(ContractSerializationDefaults.JsonSerializerOptions) { WriteIndented = true };

  public static bool TryNormalize
  (
    Type commandType,
    string? argumentsJson,
    out string suggestionJson,
    out string? error,
    out IReadOnlyList<string> fields
  )
  {
    ArgumentNullException.ThrowIfNull(commandType);
    if (string.IsNullOrWhiteSpace(argumentsJson))
    {
      return NoMatch(commandType, out suggestionJson, out error, out fields);
    }

    JsonNode? jsonNode;
    try
    {
      jsonNode = JsonNode.Parse(argumentsJson);
    }
    catch (JsonException jsonException)
    {
      suggestionJson = "";
      error = jsonException.Message;
      fields = [];
      return false;
    }

    if (jsonNode is null)
    {
      return NoMatch(commandType, out suggestionJson, out error, out fields);
    }

    if (jsonNode is not JsonObject argumentsJsonObject)
    {
      suggestionJson = "";
      error = ArgumentsMustBeObjectError;
      fields = [];
      return false;
    }

    return TryNormalizeObject(commandType, argumentsJsonObject, out suggestionJson, out error, out fields);
  }

  public static bool TryNormalize
  (
    Type commandType,
    IEnumerable<KeyValuePair<string, object?>>? arguments,
    out string suggestionJson,
    out string? error,
    out IReadOnlyList<string> fields
  )
  {
    ArgumentNullException.ThrowIfNull(commandType);
    JsonObject nodeJsonObject = [];
    if (arguments is not null)
    {
      foreach (KeyValuePair<string, object?> keyValuePair in arguments)
      {
        nodeJsonObject[keyValuePair.Key] = AsNode(keyValuePair.Value);
      }
    }

    return TryNormalizeObject(commandType, nodeJsonObject, out suggestionJson, out error, out fields);
  }

  public static string Render(string suggestionJson)
  {
    ArgumentNullException.ThrowIfNull(suggestionJson);
    var jsonNode = JsonNode.Parse(suggestionJson);
    return jsonNode is null ? suggestionJson : jsonNode.ToJsonString(IndentedJsonSerializerOptions);
  }
  public static IReadOnlyList<string> Apply
  (
    object target,
    string suggestionJson,
    IDictionary<string, string> filled
  )
  {
    ArgumentNullException.ThrowIfNull(target);
    ArgumentNullException.ThrowIfNull(suggestionJson);
    ArgumentNullException.ThrowIfNull(filled);

    var jsonNode = JsonNode.Parse(suggestionJson);
    if (jsonNode is not JsonObject argumentsJsonObject)
    {
      throw new InvalidOperationException("A stored draft must be a JSON object.");
    }

    Dictionary<string, PropertyInfo> properties = Properties(target.GetType());
    List<string> fields = [];
    foreach (KeyValuePair<string, JsonNode?> keyValuePair in argumentsJsonObject)
    {
      if (!properties.TryGetValue(keyValuePair.Key, out PropertyInfo? propertyInfo))
      {
        continue;
      }

      object? value = keyValuePair.Value is null || keyValuePair.Value.GetValueKind() == JsonValueKind.Null
        ? null
        : keyValuePair.Value.Deserialize(propertyInfo.PropertyType, ContractSerializationDefaults.JsonSerializerOptions);
      propertyInfo.SetValue(target, value);
      filled[propertyInfo.Name] = JsonSerializer.Serialize(value, propertyInfo.PropertyType, ContractSerializationDefaults.JsonSerializerOptions);
      fields.Add(keyValuePair.Key);
    }

    return fields;
  }

  public static bool Matches(object target, string propertyName, string canonical)
  {
    ArgumentNullException.ThrowIfNull(target);
    ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
    ArgumentNullException.ThrowIfNull(canonical);
    PropertyInfo? propertyInfo = target.GetType().GetProperty(propertyName);
    if (propertyInfo?.GetMethod is null)
    {
      return false;
    }

    object? value = propertyInfo.GetValue(target);
    return JsonSerializer.Serialize(value, propertyInfo.PropertyType, ContractSerializationDefaults.JsonSerializerOptions) == canonical;
  }

  private static bool TryNormalizeObject
  (
    Type commandType,
    JsonObject argumentsJsonObject,
    out string suggestionJson,
    out string? error,
    out IReadOnlyList<string> fields
  )
  {
    Dictionary<string, PropertyInfo> properties = Properties(commandType);
    NullabilityInfoContext nullabilityInfoContext = new();
    JsonObject normalizedJsonObject = [];
    List<string> names = [];
    foreach (KeyValuePair<string, JsonNode?> keyValuePair in argumentsJsonObject)
    {
      if (!TryMatch(properties, keyValuePair.Key, out PropertyInfo? matchedPropertyInfo) || matchedPropertyInfo is null)
      {
        continue;
      }

      JsonNode? valueJsonNode = keyValuePair.Value;
      if (!ValueFits(matchedPropertyInfo, valueJsonNode, nullabilityInfoContext, out error))
      {
        suggestionJson = "";
        fields = [];
        return false;
      }

      string camel = JsonNamingPolicy.CamelCase.ConvertName(matchedPropertyInfo.Name);
      normalizedJsonObject[camel] = valueJsonNode?.DeepClone();
      names.Add(camel);
    }

    if (names.Count == 0)
    {
      return NoMatch(commandType, out suggestionJson, out error, out fields);
    }

    suggestionJson = normalizedJsonObject.ToJsonString();
    error = null;
    fields = names;
    return true;
  }

  private static bool NoMatch(Type commandType, out string suggestionJson, out string? error, out IReadOnlyList<string> fields)
  {
    suggestionJson = "";
    List<string> keys = [.. Properties(commandType).Keys];
    keys.Sort(StringComparer.Ordinal);
    error = NoFieldMatchedPrefix + " Accepted keys: " + string.Join(", ", keys) + ".";
    fields = [];
    return false;
  }

  private static Dictionary<string, PropertyInfo> Properties(Type type)
  {
    Dictionary<string, PropertyInfo> properties = new(StringComparer.Ordinal);
    foreach (PropertyInfo propertyInfo in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
    {
      if (propertyInfo.GetMethod is null || propertyInfo.GetMethod.GetParameters().Length > 0 || propertyInfo.SetMethod is null)
      {
        continue;
      }

      properties[JsonNamingPolicy.CamelCase.ConvertName(propertyInfo.Name)] = propertyInfo;
    }

    return properties;
  }

  private static bool TryMatch
  (
    Dictionary<string, PropertyInfo> properties,
    string key,
    out PropertyInfo? propertyInfo
  )
  {
    if (properties.TryGetValue(key, out propertyInfo))
    {
      return true;
    }

    PropertyInfo? foundPropertyInfo = null;
    foreach (KeyValuePair<string, PropertyInfo> keyValuePair in properties)
    {
      if (!string.Equals(keyValuePair.Key, key, StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      if (foundPropertyInfo is not null)
      {
        propertyInfo = null;
        return false;
      }

      foundPropertyInfo = keyValuePair.Value;
    }

    propertyInfo = foundPropertyInfo;
    return foundPropertyInfo is not null;
  }

  private static bool ValueFits
  (
    PropertyInfo propertyInfo,
    JsonNode? jsonNode,
    NullabilityInfoContext nullabilityInfoContext,
    out string? error
  )
  {
    string camel = JsonNamingPolicy.CamelCase.ConvertName(propertyInfo.Name);
    if (jsonNode is null || jsonNode.GetValueKind() == JsonValueKind.Null)
    {
      if (!IsNullable(propertyInfo, nullabilityInfoContext))
      {
        error = camel + " cannot be null.";
        return false;
      }

      error = null;
      return true;
    }

    Type type = Nullable.GetUnderlyingType(propertyInfo.PropertyType) ?? propertyInfo.PropertyType;
    JsonValueKind jsonValueKind = jsonNode.GetValueKind();
    if (type == typeof(string))
    {
      if (jsonValueKind != JsonValueKind.String)
      {
        error = camel + " must be a string.";
        return false;
      }
    }
    else if (type == typeof(bool))
    {
      if (jsonValueKind is not JsonValueKind.True and not JsonValueKind.False)
      {
        error = camel + " must be a boolean.";
        return false;
      }
    }
    else if (type.IsEnum || type == typeof(Guid) || type == typeof(DateTime) || type == typeof(DateTimeOffset))
    {
      if (jsonValueKind != JsonValueKind.String)
      {
        error = camel + " must be a string.";
        return false;
      }
    }
    else if (IsInteger(type))
    {
      if (jsonValueKind != JsonValueKind.Number)
      {
        error = camel + " must be an integer.";
        return false;
      }
    }
    else if (IsNumber(type))
    {
      if (jsonValueKind != JsonValueKind.Number)
      {
        error = camel + " must be a number.";
        return false;
      }
    }

    try
    {
      _ = jsonNode.Deserialize(propertyInfo.PropertyType, ContractSerializationDefaults.JsonSerializerOptions);
    }
    catch (JsonException)
    {
      error = camel + " is not a valid " + type.Name + ".";
      return false;
    }

    error = null;
    return true;
  }

  private static bool IsNullable(PropertyInfo propertyInfo, NullabilityInfoContext nullabilityInfoContext)
  {
    if (Nullable.GetUnderlyingType(propertyInfo.PropertyType) is not null)
    {
      return true;
    }

    if (propertyInfo.PropertyType.IsValueType)
    {
      return false;
    }

    return nullabilityInfoContext.Create(propertyInfo).WriteState == NullabilityState.Nullable;
  }

  private static bool IsInteger(Type type) =>
    type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
    || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong);

  private static bool IsNumber(Type type) =>
    type == typeof(float) || type == typeof(double) || type == typeof(decimal);

  private static JsonNode? AsNode(object? value)
  {
    if (value is null)
    {
      return null;
    }

    if (value is JsonElement element)
    {
      return JsonNode.Parse(element.GetRawText());
    }

    if (value is JsonNode jsonNode)
    {
      return jsonNode.DeepClone();
    }

    return JsonSerializer.SerializeToNode(value, ContractSerializationDefaults.JsonSerializerOptions);
  }
}
