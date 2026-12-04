#region Purpose
// Proves SharedProblemDetails round-trips server ProblemDetails payloads losslessly.
#endregion

#region Design
// The type's contract (see its Design region) is lossless interchange with
// Microsoft.AspNetCore.Mvc.ProblemDetails — the validation "errors" dictionary must survive via
// the Extensions extension-data catch-all, since that is what the SPA renders for 400 responses.
#endregion

namespace SharedProblemDetails_;

internal class SharedProblemDetails_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SharedProblemDetails_Should>();

  public static Task SerializeAndDeserialize_Preserving_Extensions()
  {
    const string serverPayload =
      """
      {
        "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        "title": "One or more validation errors occurred.",
        "status": 400,
        "detail": "See errors.",
        "instance": "/api/admin/roles",
        "errors": { "Name": ["'Name' must not be empty."] },
        "traceId": "00-abc-def-00"
      }
      """;

    SharedProblemDetails? parsedSharedProblemDetails =
      JsonSerializer.Deserialize<SharedProblemDetails>(serverPayload, ContractSerialization.JsonSerializerOptions);

    parsedSharedProblemDetails.ShouldNotBeNull();
    parsedSharedProblemDetails.Status.ShouldBe(400);
    parsedSharedProblemDetails.Title.ShouldBe("One or more validation errors occurred.");
    parsedSharedProblemDetails.Extensions.ShouldContainKey("errors");
    parsedSharedProblemDetails.Extensions.ShouldContainKey("traceId");

    string reserialized = JsonSerializer.Serialize(parsedSharedProblemDetails, ContractSerialization.JsonSerializerOptions);
    reserialized.ShouldContain("errors");
    reserialized.ShouldContain("traceId");
    return Task.CompletedTask;
  }
}
