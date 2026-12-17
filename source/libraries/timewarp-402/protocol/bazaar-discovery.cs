#region Purpose
// The x402 Bazaar discovery declaration a paid resource puts in its 402 so facilitators can catalog it.
#endregion

#region Design
// Task 309. Mirrors @x402/extensions/bazaar declareDiscoveryExtension (createQueryDiscoveryExtension
// and createBodyDiscoveryExtension) plus the method narrowing its server extension's
// enrichDeclaration does at request time: the host knows the HTTP method of the request it is
// answering, so the schema's method enum is that one method and "method" is required.
// ToExtensionJsonObject returns the value of extensions.bazaar: {info, schema}. info.input is
// {type: "http", method, queryParams} for GET, HEAD, and DELETE, and {type: "http", method,
// bodyType, body} for POST, PUT, and PATCH. info.output {type: "json", example} and its schema are
// present only when OutputExampleJsonNode is set. InputJsonObject defaults to {} and InputSchemaJsonObject to {properties: {}},
// as the SDK defaults do. Schemas are JSON Schema 2020-12 and must not carry an external $ref or
// $id (facilitators reject them). PaymentChallengeBuilder writes the declaration into the
// challenge's extensions; a buyer echoes it into its payment payload, which is what catalogs.
#endregion

namespace TimeWarp.X402;

public sealed record BazaarDiscovery
{
  public const string ExtensionKey = "bazaar";

  public const string JsonSchemaDialect = "https://json-schema.org/draft/2020-12/schema";

  private static readonly string[] BodyMethods = ["POST", "PUT", "PATCH"];

  public required string Method { get; init; }

  public JsonObject? InputJsonObject { get; init; }

  public JsonObject? InputSchemaJsonObject { get; init; }

  public string BodyType { get; init; } = "json";

  public JsonNode? OutputExampleJsonNode { get; init; }

  public JsonObject? OutputSchemaJsonObject { get; init; }

  public bool HasBody => BodyMethods.Contains(Method.ToUpperInvariant(), StringComparer.Ordinal);

  public JsonObject ToExtensionJsonObject()
  {
    string method = Method.ToUpperInvariant();
    bool hasBody = HasBody;

    JsonObject inputInfoJsonObject = new()
    {
      ["type"] = "http",
      ["method"] = method,
    };
    JsonObject inputPropertiesJsonObject = new()
    {
      ["type"] = new JsonObject { ["type"] = "string", ["const"] = "http" },
      ["method"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(method) },
    };
    JsonArray requiredJsonArray = new("type", "method");
    JsonObject inputSchemaJsonObject = (JsonObject?)InputSchemaJsonObject?.DeepClone() ?? new JsonObject { ["properties"] = new JsonObject() };

    if (hasBody)
    {
      inputInfoJsonObject["bodyType"] = BodyType;
      inputInfoJsonObject["body"] = InputJsonObject?.DeepClone() ?? new JsonObject();
      inputPropertiesJsonObject["bodyType"] = new JsonObject
      {
        ["type"] = "string",
        ["enum"] = new JsonArray("json", "form-data", "text"),
      };
      inputPropertiesJsonObject["body"] = inputSchemaJsonObject;
      requiredJsonArray.Add("bodyType");
      requiredJsonArray.Add("body");
    }
    else
    {
      inputInfoJsonObject["queryParams"] = InputJsonObject?.DeepClone() ?? new JsonObject();
      JsonObject queryParamsSchemaJsonObject = new() { ["type"] = "object" };
      foreach (KeyValuePair<string, JsonNode?> keyValuePair in inputSchemaJsonObject)
      {
        queryParamsSchemaJsonObject[keyValuePair.Key] = keyValuePair.Value?.DeepClone();
      }

      inputPropertiesJsonObject["queryParams"] = queryParamsSchemaJsonObject;
    }

    JsonObject infoJsonObject = new() { ["input"] = inputInfoJsonObject };
    JsonObject schemaPropertiesJsonObject = new()
    {
      ["input"] = new JsonObject
      {
        ["type"] = "object",
        ["properties"] = inputPropertiesJsonObject,
        ["required"] = requiredJsonArray,
        ["additionalProperties"] = false,
      },
    };

    if (OutputExampleJsonNode is not null)
    {
      infoJsonObject["output"] = new JsonObject
      {
        ["type"] = "json",
        ["example"] = OutputExampleJsonNode.DeepClone(),
      };
      JsonObject exampleSchemaJsonObject = new() { ["type"] = "object" };
      if (OutputSchemaJsonObject is not null)
      {
        foreach (KeyValuePair<string, JsonNode?> keyValuePair in OutputSchemaJsonObject)
        {
          exampleSchemaJsonObject[keyValuePair.Key] = keyValuePair.Value?.DeepClone();
        }
      }

      schemaPropertiesJsonObject["output"] = new JsonObject
      {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
          ["type"] = new JsonObject { ["type"] = "string" },
          ["example"] = exampleSchemaJsonObject,
        },
        ["required"] = new JsonArray("type"),
      };
    }

    return new JsonObject
    {
      ["info"] = infoJsonObject,
      ["schema"] = new JsonObject
      {
        ["$schema"] = JsonSchemaDialect,
        ["type"] = "object",
        ["properties"] = schemaPropertiesJsonObject,
        ["required"] = new JsonArray("input"),
      },
    };
  }
}
