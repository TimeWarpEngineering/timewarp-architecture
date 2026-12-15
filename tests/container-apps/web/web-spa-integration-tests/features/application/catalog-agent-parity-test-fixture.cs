#region Purpose
// Shared private helpers for the parity tests in the CatalogAgent_Should partial class.
#endregion

namespace CatalogAgent_;

internal partial class CatalogAgent_Should
{

  private static async Task AssertSameSurfaceAsync
  (
    ClaimsPrincipal claimsPrincipal,
    IAuthorizationService authorizationService,
    IActionCatalog actionCatalog,
    string route,
    AgentEditMode agentEditMode
  )
  {
    IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
    (
      claimsPrincipal,
      authorizationService,
      actionCatalog.Entries,
      route,
      agentEditMode,
      CancellationToken.None
    );
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(selected);
    IReadOnlyList<WebMcpToolDescriptor> web = await WebMcpPublisher.DescribeAsync
    (
      claimsPrincipal,
      authorizationService,
      actionCatalog,
      route,
      agentEditMode,
      CancellationToken.None
    );
    string because = $"{route} {agentEditMode}";
    catalogAgentFunctions.Tools.Count.ShouldBe(web.Count, because);
    for (int index = 0; index < web.Count; index++)
    {
      AITool aiTool = catalogAgentFunctions.Tools[index];
      WebMcpToolDescriptor webMcpToolDescriptor = web[index];
      aiTool.Name.ShouldBe(webMcpToolDescriptor.Name, because);
      CatalogToolName.IsWireName(aiTool.Name).ShouldBeTrue($"{because} {aiTool.Name}");
      CatalogToolName.IsWireName(webMcpToolDescriptor.Name).ShouldBeTrue($"{because} {webMcpToolDescriptor.Name}");
      aiTool.Name.ShouldBe(index < selected.Count ? selected[index].WireName : PageAgentContext.ToolName, because);
      aiTool.Description.ShouldBe(webMcpToolDescriptor.Description, because);
      (aiTool is ApprovalRequiredAIFunction).ShouldBe(webMcpToolDescriptor.RequiresApproval, $"{because} {webMcpToolDescriptor.Name}");
      AIFunction aiFunction = aiTool.ShouldBeAssignableTo<AIFunction>();
      using JsonDocument aiSchemaJsonDocument = JsonDocument.Parse(aiFunction.JsonSchema.GetRawText());
      using JsonDocument mcpSchemaJsonDocument = JsonDocument.Parse(webMcpToolDescriptor.InputSchemaJson);
      JsonElement.DeepEquals(aiSchemaJsonDocument.RootElement, mcpSchemaJsonDocument.RootElement)
        .ShouldBeTrue($"{because} {webMcpToolDescriptor.Name}");
    }
  }

  private static async Task RememberConversationAsync
  (
    SpaTestScope spaTestScope,
    AgentSurfaceState agentSurfaceState,
    IReadOnlyList<string> scopes,
    bool expired
  )
  {
    AuthenticationState authenticationState = await spaTestScope.ServiceProvider
      .GetRequiredService<AuthenticationStateProvider>()
      .GetAuthenticationStateAsync();
    PrincipalId principalId = PrincipalId.Parse(authenticationState.User.FindFirst(ClaimTypes.NameIdentifier)!.Value, provider: null);
    DateTimeOffset utcNow = expired ? FutureNoon().AddDays(-3) : FutureNoon();
    AgentConversationCredential agentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      principalId,
      scopes,
      utcNow,
      TimeSpan.FromHours(1)
    );
    await agentSurfaceState.SetConversation
    (
      agentConversationCredential.AgentConversationId,
      agentConversationCredential.PrincipalId,
      [.. agentConversationCredential.Scopes],
      agentConversationCredential.ExpiresAt,
      agentConversationCredential.DisplayName
    );
  }

  private static async Task<IReadOnlyList<CatalogAgentTool>> SelectForSessionAsync
  (
    SpaTestScope spaTestScope,
    AgentEditMode agentEditMode
  )
  {
    AuthenticationState authenticationState = await spaTestScope.ServiceProvider
      .GetRequiredService<AuthenticationStateProvider>()
      .GetAuthenticationStateAsync();
    return await CatalogAgentToolSet.SelectAsync
    (
      authenticationState.User,
      spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>(),
      spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries,
      PageAgentScope.FromNavigation(spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>()),
      agentEditMode,
      CancellationToken.None
    );
  }

  private static DateTimeOffset FutureNoon() =>
    new(DateTimeOffset.UtcNow.UtcDateTime.Date.AddDays(1).AddHours(12), TimeSpan.Zero);

  private static AIFunctionArguments Arguments(SpaTestScope spaTestScope, string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    Dictionary<string, object?> values = [];
    foreach (JsonProperty jsonProperty in jsonDocument.RootElement.EnumerateObject())
    {
      values[jsonProperty.Name] = jsonProperty.Value.Clone();
    }

    return new AIFunctionArguments(values) { Services = spaTestScope.ServiceProvider };
  }

  private static void ShouldReport(string json, string message)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    jsonDocument.RootElement.GetProperty("error").GetString().ShouldBe(message);
  }
}
