#region Purpose
// Binds a tool-call argument object onto the positional array ActionCatalogEntry.Execute expects.
#endregion

#region Design
// Names match ActionCatalogParameter.Name, case-insensitive. JsonElement and other JSON values
// become the parameter's CLR type so ActionCatalogArguments.Get receives a real instance:
// it converts scalars, and it does not deserialize arbitrary complex objects.
// Missing optional trailing arguments are omitted.
// Options derive from ContractSerializationDefaults (camelCase, PascalCase string enums with
// integers refused), so a nested enum binds from the member name the schema advertises. The copy
// only adds case-insensitive property reads, because a model may echo a property in another case.
// Render is the canonical view of the bound values (parameter name to value, seam options) that
// the WebMCP banner shows, so the person approves exactly what Execute receives.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogAgentArguments
{
  private static readonly JsonSerializerOptions JsonSerializerOptions =
    new(ContractSerializationDefaults.JsonSerializerOptions) { PropertyNameCaseInsensitive = true };

  private static readonly JsonSerializerOptions RenderJsonSerializerOptions =
    new(ContractSerializationDefaults.JsonSerializerOptions) { WriteIndented = true };

  public static object?[] Bind(ActionCatalogEntry actionCatalogEntry, IReadOnlyDictionary<string, object?>? arguments)
  {
    ArgumentNullException.ThrowIfNull(actionCatalogEntry);
    IReadOnlyDictionary<string, object?> values = arguments ?? new Dictionary<string, object?>();
    object?[] bound = new object?[actionCatalogEntry.Parameters.Count];
    int lastProvided = -1;

    for (int index = 0; index < actionCatalogEntry.Parameters.Count; index++)
    {
      ActionCatalogParameter actionCatalogParameter = actionCatalogEntry.Parameters[index];
      if (!TryGet(values, actionCatalogParameter.Name, out object? raw))
      {
        if (actionCatalogParameter.IsRequired)
        {
          throw new ArgumentException($"Action '{actionCatalogEntry.Name}' is missing argument '{actionCatalogParameter.Name}'.");
        }

        continue;
      }

      bound[index] = ConvertValue(raw, actionCatalogParameter.ClrType);
      lastProvided = index;
    }

    if (lastProvided < actionCatalogEntry.Parameters.Count - 1)
    {
      object?[] trimmed = new object?[lastProvided + 1];
      Array.Copy(bound, trimmed, trimmed.Length);
      return trimmed;
    }

    return bound;
  }

  public static string Render(ActionCatalogEntry actionCatalogEntry, object?[] bound)
  {
    ArgumentNullException.ThrowIfNull(actionCatalogEntry);
    ArgumentNullException.ThrowIfNull(bound);
    JsonObject renderedJsonObject = [];
    for (int index = 0; index < bound.Length && index < actionCatalogEntry.Parameters.Count; index++)
    {
      ActionCatalogParameter actionCatalogParameter = actionCatalogEntry.Parameters[index];
      renderedJsonObject[actionCatalogParameter.Name] = bound[index] is null
        ? null
        : JsonSerializer.SerializeToNode(bound[index], actionCatalogParameter.ClrType, RenderJsonSerializerOptions);
    }

    return renderedJsonObject.ToJsonString(RenderJsonSerializerOptions);
  }

  private static bool TryGet(IReadOnlyDictionary<string, object?> arguments, string name, out object? value)
  {
    if (arguments.TryGetValue(name, out value))
    {
      return true;
    }

    foreach (KeyValuePair<string, object?> keyValuePair in arguments)
    {
      if (string.Equals(keyValuePair.Key, name, StringComparison.OrdinalIgnoreCase))
      {
        value = keyValuePair.Value;
        return true;
      }
    }

    value = null;
    return false;
  }

  private static object? ConvertValue(object? raw, Type clrType)
  {
    if (raw is null)
    {
      return null;
    }

    Type targetType = Nullable.GetUnderlyingType(clrType) ?? clrType;
    if (targetType.IsInstanceOfType(raw))
    {
      return raw;
    }

    if (raw is JsonElement element)
    {
      if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
      {
        return null;
      }

      return element.Deserialize(clrType, JsonSerializerOptions);
    }

    string json = JsonSerializer.Serialize(raw, JsonSerializerOptions);
    return JsonSerializer.Deserialize(json, clrType, JsonSerializerOptions);
  }
}
