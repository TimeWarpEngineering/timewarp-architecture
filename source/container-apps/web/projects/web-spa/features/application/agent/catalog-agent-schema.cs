#region Purpose
// Builds the JSON schema a tool caller sees for one catalog entry.
#endregion

#region Design
// Each constructor parameter becomes one property. The catalog's JsonSchema is used when the
// generator emitted one (primitives). A complex parameter is one object level of public
// properties, camelCase, because v1 of the catalog stores only the CLR type name.
// Enums, top-level or one level down, are strings with an `enum` list of member names: the
// binder uses the contract seam's string-enum converter, which refuses integers.
// A typed id ([TypedId]: a value type with a public Guid Value and a static From(Guid)), top-level
// or one level down, is a uuid string. Its JSON converter reads and writes the Guid text, so an
// object schema with a value member would ask the agent for a shape that cannot bind. The @
// reference id (ResourceReferenceItem.Id) is that same text.
// Follow-up is a timewarp-state schema for complex parameters (design.md item 1).
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogAgentSchema
{
  public static string For(ActionCatalogEntry actionCatalogEntry)
  {
    ArgumentNullException.ThrowIfNull(actionCatalogEntry);
    JsonObject propertiesJsonObject = [];
    JsonArray requiredJsonArray = [];

    foreach (ActionCatalogParameter actionCatalogParameter in actionCatalogEntry.Parameters)
    {
      propertiesJsonObject[actionCatalogParameter.Name] = PropertySchema(actionCatalogParameter);
      if (actionCatalogParameter.IsRequired)
      {
        requiredJsonArray.Add((JsonNode?)actionCatalogParameter.Name);
      }
    }

    JsonObject schemaJsonObject = new()
    {
      ["type"] = "object",
      ["properties"] = propertiesJsonObject,
      ["additionalProperties"] = false,
    };

    if (requiredJsonArray.Count > 0)
    {
      schemaJsonObject["required"] = requiredJsonArray;
    }

    return schemaJsonObject.ToJsonString();
  }

  private static JsonNode PropertySchema(ActionCatalogParameter actionCatalogParameter)
  {
    if (!string.IsNullOrWhiteSpace(actionCatalogParameter.JsonSchema))
    {
      return JsonNode.Parse(actionCatalogParameter.JsonSchema) ?? new JsonObject { ["type"] = "string" };
    }

    Type type = Nullable.GetUnderlyingType(actionCatalogParameter.ClrType) ?? actionCatalogParameter.ClrType;
    if (TryPrimitiveType(type, out string? jsonType))
    {
      return new JsonObject { ["type"] = jsonType };
    }

    if (IsTypedId(type))
    {
      return TypedIdSchema();
    }

    if (type.IsEnum)
    {
      return EnumSchema(type);
    }

    return ComplexSchema(type, includeRequired: true);
  }

  public static string OptionalCommand(Type commandType)
  {
    ArgumentNullException.ThrowIfNull(commandType);
    return ComplexSchema(commandType, includeRequired: false).ToJsonString();
  }

  private static JsonObject EnumSchema(Type type)
  {
    JsonArray namesJsonArray = [];
    foreach (string name in Enum.GetNames(type))
    {
      namesJsonArray.Add((JsonNode?)name);
    }

    return new JsonObject { ["type"] = "string", ["enum"] = namesJsonArray };
  }

  private static JsonObject ComplexSchema(Type type, bool includeRequired)
  {
    JsonObject propertiesJsonObject = [];
    JsonArray requiredJsonArray = [];
    NullabilityInfoContext nullabilityInfoContext = new();

    foreach (PropertyInfo propertyInfo in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
    {
      if (propertyInfo.GetMethod is null || propertyInfo.GetMethod.GetParameters().Length > 0)
      {
        continue;
      }

      Type propertyType = Nullable.GetUnderlyingType(propertyInfo.PropertyType) ?? propertyInfo.PropertyType;
      JsonObject nodeJsonObject = TryPrimitiveType(propertyType, out string? jsonType)
        ? new JsonObject { ["type"] = jsonType }
        : IsTypedId(propertyType)
          ? TypedIdSchema()
          : propertyType.IsEnum
            ? EnumSchema(propertyType)
            : new JsonObject { ["type"] = "string", ["description"] = propertyType.Name };

      propertiesJsonObject[JsonNamingPolicy.CamelCase.ConvertName(propertyInfo.Name)] = nodeJsonObject;

      bool nullableReference = !propertyType.IsValueType
        && nullabilityInfoContext.Create(propertyInfo).WriteState == NullabilityState.Nullable;
      if (includeRequired && !nullableReference && Nullable.GetUnderlyingType(propertyInfo.PropertyType) is null)
      {
        requiredJsonArray.Add((JsonNode?)JsonNamingPolicy.CamelCase.ConvertName(propertyInfo.Name));
      }
    }

    JsonObject schemaJsonObject = new()
    {
      ["type"] = "object",
      ["properties"] = propertiesJsonObject,
      ["additionalProperties"] = false,
    };

    if (requiredJsonArray.Count > 0)
    {
      schemaJsonObject["required"] = requiredJsonArray;
    }

    return schemaJsonObject;
  }

  private static JsonObject TypedIdSchema() => new() { ["type"] = "string", ["format"] = "uuid" };

  private static bool IsTypedId(Type type) =>
    type.IsValueType
    && !type.IsPrimitive
    && type.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public)?.PropertyType == typeof(Guid)
    && type.GetMethod("From", BindingFlags.Static | BindingFlags.Public, [typeof(Guid)]) is { } fromMethodInfo
    && fromMethodInfo.ReturnType == type;

  private static bool TryPrimitiveType(Type type, out string jsonType)
  {
    if (type == typeof(string) || type == typeof(Guid) || type == typeof(DateTime)
      || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly)
      || type == typeof(TimeSpan) || type == typeof(char))
    {
      jsonType = "string";
      return true;
    }

    if (type == typeof(bool))
    {
      jsonType = "boolean";
      return true;
    }

    if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
    {
      jsonType = "number";
      return true;
    }

    if (type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
      || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong))
    {
      jsonType = "integer";
      return true;
    }

    jsonType = "";
    return false;
  }
}
