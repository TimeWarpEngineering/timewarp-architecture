#region Purpose
// Render guide and directory snapshots without starting a Microsoft browser challenge or Graph request.
#endregion

namespace MicrosoftAdministrationRender_;

[TestTag("Unit")]
internal class MicrosoftAdministrationPages_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MicrosoftAdministrationPages_Should_>();

  private sealed class SnapshotSpa : ISpaTestApplication, IDisposable
  {
    private readonly ServiceProvider SnapshotServiceProvider = StaticRenderHost.CreateServices().BuildServiceProvider();
    public IServiceProvider ServiceProvider => SnapshotServiceProvider;
    public void Dispose() => SnapshotServiceProvider.Dispose();
  }

  private static async Task<string> RenderSnapshotAsync<TPage>(SpaTestScope spaTestScope) where TPage : IComponent
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<CascadingAuthenticationState>(
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
          {
            renderTreeBuilder.OpenComponent<TPage>(0);
            renderTreeBuilder.CloseComponent();
          })
        }));
      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
  }

  public static async Task Render_Discovery_Approval_Apply_And_Orphan_Recovery()
  {
    using SnapshotSpa snapshotSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(snapshotSpa);
    MicrosoftState microsoftState = spaTestScope.Store.GetState<MicrosoftState>();
    MicrosoftAdministration.Plan plan = new("Upgrade", "client", "SingleTenant", "https://example.test/callback",
      "operation-id", false, true, "approved-revision", true);
    async Task<string> GuideAsync(GuideAction guideAction, MicrosoftAdministration.Plan? currentPlan, bool blocked = false)
    {
      MicrosoftAdministration.GuideData guideData = new("form-token", blocked ? "Issuing password" : "Ready",
        "client", "Deployment", "organizations", "Deployment", "home", "Restricted", "home",
        "", null, guideAction, blocked, currentPlan);
      typeof(MicrosoftState).GetProperty(nameof(MicrosoftState.GuideData))!.SetValue(microsoftState, guideData);
      return await RenderSnapshotAsync<MicrosoftSetupPage>(spaTestScope);
    }

    string discover = await GuideAsync(GuideAction.Discover, null);
    discover.ShouldContain("Discover registration");
    discover.ShouldContain("guide=start&challenge=true");
    discover.ShouldContain("form-token");
    string confirm = await GuideAsync(GuideAction.Confirm, plan);
    confirm.ShouldContain("Approve changes and authorize write");
    confirm.ShouldContain("name=\"action\" value=\"confirm\"");
    confirm.ShouldContain("name=\"revision\" value=\"approved-revision\"");
    confirm.ShouldContain("SingleTenant");
    confirm.ShouldContain("https://example.test/callback");
    confirm.ShouldContain("operation-id");
    confirm.ShouldContain("Keep the client ID, redirects and credentials.");
    confirm.ShouldContain("Review the proposed changes below");
    confirm.ShouldContain("Proposed changes");
    confirm.ShouldContain("Audience observed by Graph");
    confirm.ShouldContain("Target audience");
    confirm.ShouldMatch("Create service principal</dt>\\s*<dd[^>]*>No</dd>");
    confirm.ShouldMatch("Add a 90-day credential</dt>\\s*<dd[^>]*>Yes</dd>");
    string apply = await GuideAsync(GuideAction.Apply, plan);
    apply.ShouldContain("Apply approved changes");
    apply.ShouldNotContain("Approve changes and authorize write");
    string blocked = await GuideAsync(GuideAction.Discover, plan with { CanApply = false }, true);
    blocked.ShouldContain("remove the orphan credential");
    blocked.ShouldContain("EntraProvisioning:ReconciledOperation");
    blocked.ShouldNotContain("Approve changes and authorize write");
    blocked.ShouldNotContain("Apply approved changes");
  }

  public static async Task Render_Locks_First_And_History_In_Utc()
  {
    using SnapshotSpa snapshotSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(snapshotSpa);
    DirectoryState directoryState = spaTestScope.Store.GetState<DirectoryState>();
    MicrosoftAdministration.Row[] rows = [.. Enum.GetValues<DirectoryChange>().Reverse().Select(directoryChange =>
      new MicrosoftAdministration.Row(Guid.NewGuid(), directoryChange, "Person", "person@example.test", "", [], null, false))];
    MicrosoftAdministration.Run run = new(new DateTimeOffset(2026, 12, 29, 15, 20, 0, TimeSpan.FromHours(7)),
      "Sam Rivera", "actor", [], [], [], [], 0, 0);
    MicrosoftAdministration.DirectoryData directoryData = new("token", new Uri("https://example.test/"), null, "revision", rows, [run]);
    typeof(DirectoryState).GetProperty(nameof(DirectoryState.DirectoryData))!.SetValue(directoryState, directoryData);
    string html = await RenderSnapshotAsync<DirectorySyncPage>(spaTestScope);
    html.ShouldContain("2026-12-29T08:20:00Z · Sam Rivera");
    int previous = -1;
    foreach (string heading in new[] { "To be locked", "New", "Changed", "To be unlocked", "Skipped" })
    {
      int position = html.IndexOf(heading + " · 1", StringComparison.Ordinal);
      position.ShouldBeGreaterThan(previous);
      previous = position;
    }
  }
}
