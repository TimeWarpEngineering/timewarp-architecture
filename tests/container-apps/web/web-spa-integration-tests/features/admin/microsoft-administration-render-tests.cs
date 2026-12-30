#region Purpose
// Render directory snapshots without starting a Microsoft browser challenge or Graph request.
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

  public static async Task Render_Locks_First_And_History_In_Utc()
  {
    using SnapshotSpa snapshotSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(snapshotSpa);
    DirectoryState directoryState = spaTestScope.Store.GetState<DirectoryState>();
    MicrosoftAdministration.Row[] rows = [.. Enum.GetValues<DirectoryChange>().Reverse().Select(directoryChange =>
      new MicrosoftAdministration.Row(Guid.NewGuid(), directoryChange, "Person", "person@example.test", "", [], null, false))];
    MicrosoftAdministration.Run run = new(new DateTimeOffset(2026, 12, 29, 15, 20, 0, TimeSpan.FromHours(7)),
      "Sam Rivera", "actor", [], [], [], [], 0, 0);
    MicrosoftAdministration.DirectoryData directoryData = new("token", new Uri("https://example.test/"), "Graph permission is missing.", "revision", rows, [run], PermissionMissing: true);
    typeof(DirectoryState).GetProperty(nameof(DirectoryState.DirectoryData))!.SetValue(directoryState, directoryData);
    string html = await RenderSnapshotAsync<DirectorySyncPage>(spaTestScope);
    html.ShouldContain("2026-12-29T08:20:00Z · Sam Rivera");
    html.ShouldContain("/admin/microsoft-365");
    typeof(DirectoryState).GetProperty(nameof(DirectoryState.DirectoryData))!.SetValue(directoryState,
      directoryData with { Notice = "Applied the reviewed selection.", PermissionMissing = false });
    string applied = await RenderSnapshotAsync<DirectorySyncPage>(spaTestScope);
    applied.ShouldContain("Applied the reviewed selection.");
    applied.ShouldNotContain("/admin/microsoft-365");
    int previous = -1;
    foreach (string heading in new[] { "To be locked", "New", "Changed", "To be unlocked", "Skipped" })
    {
      int position = html.IndexOf(heading + " · 1", StringComparison.Ordinal);
      position.ShouldBeGreaterThan(previous);
      previous = position;
    }
  }
}
