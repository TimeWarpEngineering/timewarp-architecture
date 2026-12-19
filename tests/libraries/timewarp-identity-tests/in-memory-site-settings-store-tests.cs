#region Purpose
// In-memory ISiteSettingsStore: get/add/update/concurrency.
#endregion

namespace SiteSettingsStore_;

internal class InMemory_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InMemory_Given_>();

  public static async Task Get_Empty_Should_Return_Null()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    SiteSettings? foundSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    foundSiteSettings.ShouldBeNull();
  }

  public static async Task Add_Then_Get_Should_RoundTrip()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    SiteSettings createdSiteSettings = SiteSettings.Create(
      entraSignInEnabled: true,
      entraAllowBootstrap: true,
      passkeyPromptMode: PasskeyPromptMode.Required);

    await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
    SiteSettings? foundSiteSettings = await inMemorySiteSettingsStore.GetAsync();

    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings!.EntraSignInEnabled.ShouldBeTrue();
    foundSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
    foundSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    foundSiteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
    foundSiteSettings.Version.ShouldBe(0);
    ReferenceEquals(foundSiteSettings, createdSiteSettings).ShouldBeFalse();
  }

  public static async Task Duplicate_Add_Should_Throw()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
    await Should.ThrowAsync<InvalidOperationException>(() => inMemorySiteSettingsStore.AddAsync(SiteSettings.Create()));
  }

  public static async Task Update_Should_Advance_Version()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    SiteSettings snapshotSiteSettings = SiteSettings.Create().Snapshot(7);
    snapshotSiteSettings.Version.ShouldBe(7);
    await inMemorySiteSettingsStore.AddAsync(snapshotSiteSettings);
    SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    currentSiteSettings!.Version.ShouldBe(7);
    currentSiteSettings.ReplacePolicy(true, false, PasskeyPromptMode.Soft);
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);

    SiteSettings? afterSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    afterSiteSettings.ShouldNotBeNull();
    afterSiteSettings!.EntraSignInEnabled.ShouldBeTrue();
    afterSiteSettings.Version.ShouldBe(EntityVersion.Next(7));
  }

  public static async Task Stale_Update_Should_Throw_And_Leave_Store()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
    SiteSettings? siteSettings = await inMemorySiteSettingsStore.GetAsync();
    SiteSettings? bSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    siteSettings.ShouldNotBeNull();
    bSiteSettings.ShouldNotBeNull();
    siteSettings!.ReplacePolicy(true, false, PasskeyPromptMode.Soft);
    await inMemorySiteSettingsStore.UpdateAsync(siteSettings);

    bSiteSettings!.ReplacePolicy(false, true, PasskeyPromptMode.Required);
    ConcurrencyConflictException concurrencyConflictException =
      await Should.ThrowAsync<ConcurrencyConflictException>(() => inMemorySiteSettingsStore.UpdateAsync(bSiteSettings));
    concurrencyConflictException.ExpectedVersion.ShouldBe(0);
    concurrencyConflictException.ActualVersion.ShouldBe(1);

    SiteSettings? storedSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    storedSiteSettings.ShouldNotBeNull();
    storedSiteSettings!.EntraSignInEnabled.ShouldBeTrue();
    storedSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
    storedSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
  }
}
