#region Purpose
// Pins request-body casing at the contract seam: the SPA api service must serialize POST bodies
// with the seam options (camelCase), not compiler defaults ( latent PascalCase leak).
#endregion

#region Design
// Black-box through the public GetResponse path: a capturing HttpMessageHandler stands in for the
// server, so the test exercises the real PrepareContent/transport code without exposing internals.
// ASP.NET Core's binder is case-insensitive, so no integration test can catch a casing regression —
// only a direct assertion on the wire body can. No Aspire host required.
#endregion

namespace ApiService_;

internal class RequestBody_Should
{
  private sealed class CapturingHandler : HttpMessageHandler
  {
    public string? CapturedBody;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      CapturedBody = request.Content is null
        ? null
        : await request.Content.ReadAsStringAsync(cancellationToken);

      string responseJson = JsonSerializer.Serialize(new CreateTodoItem.Response(), ContractSerializationDefaults.JsonSerializerOptions);
      return new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
      };
    }
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RequestBody_Should>();

  public static async Task Serialize_With_The_Seam_Options()
  {
    using var capturingHandler = new CapturingHandler();
    using var httpClient = new HttpClient(capturingHandler) { BaseAddress = new Uri("https://localhost/") };
    var apiServerApiService = new ApiServerApiService(httpClient, new MockAccessTokenProvider(), ContractSerializationDefaults.JsonSerializerOptions);

    var command = new CreateTodoItem.Command { ListId = 7, Title = "Seam check", Priority = 1 };

    await apiServerApiService.GetResponse<CreateTodoItem.Response>(command, CancellationToken.None);

    capturingHandler.CapturedBody.ShouldNotBeNull();
    capturingHandler.CapturedBody.ShouldContain("\"title\"", Case.Sensitive);
    capturingHandler.CapturedBody.ShouldContain("\"listId\"", Case.Sensitive);
    capturingHandler.CapturedBody.ShouldNotContain("\"Title\"", Case.Sensitive);
    capturingHandler.CapturedBody.ShouldNotContain("\"ListId\"", Case.Sensitive);
  }
}
