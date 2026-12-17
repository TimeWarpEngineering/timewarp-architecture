#region Purpose
// The x402 Bazaar discovery declaration: query and body shapes, and its place in the PAYMENT-REQUIRED challenge with an absolute resource URL.
#endregion

#region Design
// The expected shapes are those @x402/extensions/bazaar declareDiscoveryExtension builds, with
// the method enum narrowed as its server extension does at request time. The challenge cases
// decode the header a buyer receives, not the in-memory payload.
#endregion

namespace BazaarDiscovery_;

internal class Declaration
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Declaration>();

  private const string PayTo = "0x000000000000000000000000000000000000dEaD";

  private static readonly JsonObject ThankYouJsonObject = new() { ["message"] = "Thanks", ["tip"] = true };

  public static Task Get_declares_http_query_input_and_json_output()
  {
    JsonObject bazaarJsonObject = new BazaarDiscovery { Method = "get", OutputExampleJsonNode = ThankYouJsonObject }.ToExtensionJsonObject();

    JsonNode inputJsonNode = bazaarJsonObject["info"]!["input"]!;
    inputJsonNode["type"]!.GetValue<string>().ShouldBe("http");
    inputJsonNode["method"]!.GetValue<string>().ShouldBe("GET");
    inputJsonNode["queryParams"]!.AsObject().Count.ShouldBe(0);
    inputJsonNode.AsObject().ContainsKey("body").ShouldBeFalse();
    bazaarJsonObject["info"]!["output"]!["type"]!.GetValue<string>().ShouldBe("json");
    bazaarJsonObject["info"]!["output"]!["example"]!["message"]!.GetValue<string>().ShouldBe("Thanks");

    JsonNode schemaJsonNode = bazaarJsonObject["schema"]!;
    schemaJsonNode["$schema"]!.GetValue<string>().ShouldBe(BazaarDiscovery.JsonSchemaDialect);
    JsonNode inputSchemaJsonNode = schemaJsonNode["properties"]!["input"]!;
    inputSchemaJsonNode["properties"]!["method"]!["enum"]!.AsArray().Select(static methodJsonNode => methodJsonNode!.GetValue<string>()).ShouldBe(["GET"]);
    inputSchemaJsonNode["required"]!.AsArray().Select(static requiredJsonNode => requiredJsonNode!.GetValue<string>()).ShouldBe(["type", "method"]);
    inputSchemaJsonNode["additionalProperties"]!.GetValue<bool>().ShouldBeFalse();
    inputSchemaJsonNode["properties"]!["queryParams"]!["type"]!.GetValue<string>().ShouldBe("object");
    schemaJsonNode["properties"]!["output"]!["required"]!.AsArray().Single()!.GetValue<string>().ShouldBe("type");
    schemaJsonNode["required"]!.AsArray().Single()!.GetValue<string>().ShouldBe("input");
    return Task.CompletedTask;
  }

  public static Task Post_declares_a_json_body()
  {
    JsonObject bazaarJsonObject = new BazaarDiscovery { Method = "POST" }.ToExtensionJsonObject();

    JsonNode inputJsonNode = bazaarJsonObject["info"]!["input"]!;
    inputJsonNode["method"]!.GetValue<string>().ShouldBe("POST");
    inputJsonNode["bodyType"]!.GetValue<string>().ShouldBe("json");
    inputJsonNode["body"]!.AsObject().Count.ShouldBe(0);
    inputJsonNode.AsObject().ContainsKey("queryParams").ShouldBeFalse();
    bazaarJsonObject["info"]!.AsObject().ContainsKey("output").ShouldBeFalse();
    JsonNode inputSchemaJsonNode = bazaarJsonObject["schema"]!["properties"]!["input"]!;
    inputSchemaJsonNode["required"]!.AsArray().Select(static requiredJsonNode => requiredJsonNode!.GetValue<string>()).ShouldBe(["type", "method", "bodyType", "body"]);
    inputSchemaJsonNode["properties"]!["bodyType"]!["enum"]!.AsArray().Count.ShouldBe(3);
    bazaarJsonObject["schema"]!["properties"]!.AsObject().ContainsKey("output").ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Challenge_header_carries_extensions_bazaar_and_an_absolute_resource_url()
  {
    PaymentOptions paymentOptions = PaymentOptions.CreateTestnetDefaults(PayTo, "/api/tip") with
    {
      BazaarDiscovery = new BazaarDiscovery { Method = "GET", OutputExampleJsonNode = ThankYouJsonObject },
      ResourceOrigin = "https://tips.example.test/",
    };

    (_, string header) = PaymentChallengeBuilder.Build(paymentOptions);

    using var headerJsonDocument = JsonDocument.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(header)!);
    JsonElement rootJsonElement = headerJsonDocument.RootElement;
    rootJsonElement.GetProperty("resource").GetProperty("url").GetString().ShouldBe("https://tips.example.test/api/tip");
    JsonElement bazaarJsonElement = rootJsonElement.GetProperty("extensions").GetProperty("bazaar");
    bazaarJsonElement.GetProperty("info").GetProperty("input").GetProperty("method").GetString().ShouldBe("GET");
    bazaarJsonElement.GetProperty("info").GetProperty("output").GetProperty("example").GetProperty("tip").GetBoolean().ShouldBeTrue();
    bazaarJsonElement.GetProperty("schema").GetProperty("type").GetString().ShouldBe("object");
    return Task.CompletedTask;
  }

  public static Task No_declaration_leaves_extensions_out_and_the_resource_relative()
  {
    (_, string header) = PaymentChallengeBuilder.Build(PaymentOptions.CreateTestnetDefaults(PayTo, "/api/tip"));

    using var headerJsonDocument = JsonDocument.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(header)!);
    headerJsonDocument.RootElement.TryGetProperty("extensions", out _).ShouldBeFalse();
    headerJsonDocument.RootElement.GetProperty("resource").GetProperty("url").GetString().ShouldBe("/api/tip");
    return Task.CompletedTask;
  }
}
