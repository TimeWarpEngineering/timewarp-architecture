#region Purpose
// SiteSettings.AssistantName: default Akili, rename trims, invalid names throw, rename survives the store.
#endregion

#region Design
// Rename_Should_Reject_Lone_Surrogate: A lone surrogate cannot be an [Input] argument: attribute strings are stored as UTF-8 and the surrogate becomes U+FFFD, so the string is built here.
#endregion

namespace SiteSettingsAssistantName_;

internal class SiteSettings_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SiteSettings_Given_>();

  public static Task Create_Should_Default_To_Akili()
  {
    SiteSettings.Create().AssistantName.ShouldBe("Akili");
    AssistantNameRules.Default.ShouldBe("Akili");
    return Task.CompletedTask;
  }

  public static Task Rename_Should_Trim()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.RenameAssistant("  Zawadi  ");
    siteSettings.AssistantName.ShouldBe("Zawadi");
    return Task.CompletedTask;
  }

  [Input("")]
  [Input("   ")]
  [Input("123456789012345678901234567890123")]
  [Input("<script>")]
  [Input("Ak\u0000ili")]
  [Input("Ak\u2028ili")]
  [Input("Ak\u202Eili")]
  [Input("Ak\u200Bili")]
  [Input("Ak\U000E0041ili")]
  public static Task Rename_Should_Reject_Invalid_Names(string name)
  {
    SiteSettings siteSettings = SiteSettings.Create();
    Should.Throw<ArgumentException>(() => siteSettings.RenameAssistant(name));
    siteSettings.AssistantName.ShouldBe("Akili");
    return Task.CompletedTask;
  }

  public static Task Rename_Should_Reject_Lone_Surrogate()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    string name = "Ak" + (char)0xD800 + "ili";
    Should.Throw<ArgumentException>(() => siteSettings.RenameAssistant(name));
    siteSettings.AssistantName.ShouldBe("Akili");
    return Task.CompletedTask;
  }

  [Input("Akili \U0001F916")]
  [Input("Q&A Helper")]
  public static Task Rename_Should_Accept_Valid_Names(string name)
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.RenameAssistant(name);
    siteSettings.AssistantName.ShouldBe(name);
    return Task.CompletedTask;
  }

  public static async Task Rename_Should_Survive_Update_And_Get()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
    SiteSettings currentSiteSettings = (await inMemorySiteSettingsStore.GetAsync())!;
    currentSiteSettings.RenameAssistant("Zawadi");
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);

    SiteSettings? foundSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings.AssistantName.ShouldBe("Zawadi");
    foundSiteSettings.Version.ShouldBe(1);
  }
}
