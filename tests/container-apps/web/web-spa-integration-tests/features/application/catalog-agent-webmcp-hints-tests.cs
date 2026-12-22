#region Purpose
// WebMCP tool hints: readOnlyHint, untrustedContentHint, and the contract's operation hints on the published list.
#endregion

#region Design
// Same Aspire SPA host as the other CatalogAgent_Should files. The published list on / is read
// through WebMcpPublisher.DescribeAsync, so the hints are the ones the browser module receives.
// The contract mapping uses ClearChatTarget, the [Destructive] contract the template ships. Its
// action is not a catalog action, so the test builds the ActionCatalogEntry the way generated code
// does and passes it through WebMcpToolHints.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
  public static async Task WebMcp_Publishes_ReadOnly_Untrusted_And_Contract_Hints()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);

    IReadOnlyList<WebMcpToolDescriptor> home = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, "/", CancellationToken.None
    );
    WebMcpToolAnnotations Annotations(string name) => home.Single(webMcpToolDescriptor => webMcpToolDescriptor.Name == name).WebMcpToolAnnotations;

    Annotations(PageAgentContext.ToolName).ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { ReadOnlyHint = true, UntrustedContentHint = true });
    Annotations(AgentSiteMap.ToolName).ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { ReadOnlyHint = true });
    Annotations(AgentNavigate.ToolName).ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations);
    Annotations("Prefill_Role_CreateRole").ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations);
    Annotations("Credentials_AddPasskey").ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations);
    Annotations("Screenshot_CaptureScreenshot").ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { UntrustedContentHint = true });
#if postgres
    Annotations("Feedback_ListMyFeedback").ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { ReadOnlyHint = true, UntrustedContentHint = true });
    CatalogAgentContractHints.Hints listHints =
      CatalogAgentContractHints.For(typeof(FeedbackState.ListMyFeedbackActionSet.Action)).ShouldNotBeNull();
    listHints.RequestType.ShouldBe(typeof(ListMyFeedback.Query));
    listHints.DestructiveHint.ShouldBeNull();
#endif

    foreach (WebMcpToolDescriptor webMcpToolDescriptor in home)
    {
      if (webMcpToolDescriptor.WebMcpToolAnnotations.ReadOnlyHint)
      {
        webMcpToolDescriptor.RequiresApproval.ShouldBeFalse(webMcpToolDescriptor.Name);
      }
    }

    CatalogAgentContractHints.For(typeof(CounterState.IncrementCounterActionSet.Action)).ShouldBeNull();
    CatalogAgentContractHints.Hints clearHints =
      CatalogAgentContractHints.For(typeof(ChatTargetState.ClearChatTargetActionSet.Action)).ShouldNotBeNull();
    clearHints.RequestType.ShouldBe(typeof(ClearChatTarget.Command));
    clearHints.DestructiveHint.ShouldBe(true);
    clearHints.OpenWorldHint.ShouldBeNull();
    clearHints.Title.ShouldBeNull();

    ActionCatalogEntry clearActionCatalogEntry = new
    (
      "ChatTarget.ClearChatTarget",
      "Clear the stored site chat target.",
      [],
      ActionVisibility.Agent,
      typeof(ChatTargetState),
      typeof(ChatTargetState.ClearChatTargetActionSet.Action),
      [],
      "{}",
      static (_, _, _) => Task.CompletedTask,
      null
    );
    CatalogAgentTool clearCatalogAgentTool = new
    (
      clearActionCatalogEntry.Name,
      clearActionCatalogEntry.Description,
      "{}",
      RequiresApproval: true,
      clearActionCatalogEntry
    );
    WebMcpToolHints.For(clearCatalogAgentTool).ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { DestructiveHint = true });
    WebMcpToolHints.For(clearCatalogAgentTool with { Prefill = true }).ShouldBe(WebMcpToolAnnotations.EmptyWebMcpToolAnnotations);
    Console.WriteLine($"WEBMCP-PROOF hints path=/ {string.Join(";", home.Select(webMcpToolDescriptor => $"{webMcpToolDescriptor.Name}={webMcpToolDescriptor.WebMcpToolAnnotations}"))}");
  }
}
