#region Purpose
// SiteSettings answer scope (task 620): InstructionsOnly and empty text by default, trimmed text,
// invalid text and undefined modes throw, Effective falls back to either supplied default, and both survive the store.
#endregion

namespace SiteSettingsAssistantScope_;

internal class SiteSettings_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SiteSettings_Given_>();

  public static Task Create_Should_Default_To_InstructionsOnly_And_Empty_Text()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
    siteSettings.ScopeInstructions.ShouldBe("");
    ((int)AssistantScopeMode.InstructionsOnly).ShouldBe(0);
    ((int)AssistantScopeMode.Off).ShouldBe(1);
    return Task.CompletedTask;
  }

  [Input(ScopeInstructionsRules.Default)]
  [Input(ScopeInstructionsRules.DefaultWithoutFeedback)]
  public static Task Effective_Should_Use_The_Default_When_Empty(string defaultInstructions)
  {
    ScopeInstructionsRules.Effective("", defaultInstructions).ShouldBe(defaultInstructions);
    ScopeInstructionsRules.Effective("   ", defaultInstructions).ShouldBe(defaultInstructions);
    ScopeInstructionsRules.Effective(null, defaultInstructions).ShouldBe(defaultInstructions);
    ScopeInstructionsRules.Effective(" Only the counter. ", defaultInstructions).ShouldBe("Only the counter.");
    return Task.CompletedTask;
  }

  public static Task Default_Should_Be_The_Task_509_Scope_V2_Text()
  {
    ScopeInstructionsRules.Default.ShouldStartWith("Scope: you help only with this app: its pages, its actions and tools,");
    ScopeInstructionsRules.Default.ShouldContain("and how its own operations and API work, including when the person calls them from their own script or client. ");
    ScopeInstructionsRules.Default.ShouldEndWith("or [Feedback](/Feedback) to reach the site's team.");
    ScopeInstructionsRules.IsValid(ScopeInstructionsRules.Default).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task SetScopeInstructions_Should_Trim()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.SetScopeInstructions("  Only the counter.  ");
    siteSettings.ScopeInstructions.ShouldBe("Only the counter.");
    siteSettings.SetScopeInstructions("   ");
    siteSettings.ScopeInstructions.ShouldBe("");
    return Task.CompletedTask;
  }

  [Input("<b>scope</b>")]
  [Input("Only\nthis app")]
  [Input("Only\u202Ethis app")]
  [Input("Only\u200Bthis app")]
  public static Task SetScopeInstructions_Should_Reject_Non_Plain_Text(string text)
  {
    SiteSettings siteSettings = SiteSettings.Create();
    Should.Throw<ArgumentException>(() => siteSettings.SetScopeInstructions(text));
    siteSettings.ScopeInstructions.ShouldBe("");
    return Task.CompletedTask;
  }

  public static Task SetScopeInstructions_Should_Reject_Over_Length_Text()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    Should.Throw<ArgumentException>(() => siteSettings.SetScopeInstructions(new string('a', ScopeInstructionsRules.MaxLength + 1)));
    siteSettings.SetScopeInstructions(new string('a', ScopeInstructionsRules.MaxLength));
    siteSettings.ScopeInstructions.Length.ShouldBe(ScopeInstructionsRules.MaxLength);
    return Task.CompletedTask;
  }

  public static Task SetScopeMode_Should_Reject_Undefined_Values()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    Should.Throw<ArgumentOutOfRangeException>(() => siteSettings.SetScopeMode((AssistantScopeMode)7));
    Should.Throw<ArgumentOutOfRangeException>(() => SiteSettings.Create(assistantScopeMode: (AssistantScopeMode)7));
    siteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
    return Task.CompletedTask;
  }

  public static async Task Scope_Should_Survive_Update_And_Get()
  {
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
    SiteSettings currentSiteSettings = (await inMemorySiteSettingsStore.GetAsync())!;
    currentSiteSettings.SetScopeMode(AssistantScopeMode.Off);
    currentSiteSettings.SetScopeInstructions("Only the counter.");
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);

    SiteSettings? foundSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
    foundSiteSettings.ScopeInstructions.ShouldBe("Only the counter.");
    foundSiteSettings.Version.ShouldBe(1);
  }
}
