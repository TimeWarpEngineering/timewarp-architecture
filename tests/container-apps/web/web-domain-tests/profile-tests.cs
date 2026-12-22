#region Purpose
// Profile create, rename, language, region, theme, and notification changes.
#endregion

namespace Profile_;

internal class Create
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Create>();

  public static Task Sets_properties()
  {
    Profile profile = Profile.Create("Ada Lovelace", "en-US", "US", "dark");

    profile.DisplayName.ShouldBe("Ada Lovelace");
    profile.Language.ShouldBe("en-US");
    profile.Region.ShouldBe("US");
    profile.Theme.ShouldBe("dark");
    profile.Notifications.ShouldBeFalse();
    profile.Id.IsEmpty.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Assigns_distinct_ids()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Profile bProfile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.Id.ShouldNotBe(bProfile.Id);
    return Task.CompletedTask;
  }

  public static Task Rejects_null_displayName()
  {
    Should.Throw<ArgumentException>(() => Profile.Create(null!, "en-US", "US", "dark"));
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace_displayName()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("   ", "en-US", "US", "dark"));
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace_language()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "   ", "US", "dark"));
    return Task.CompletedTask;
  }

  public static Task Rejects_language_with_trailing_junk()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "en-US asdfasdf", "US", "dark"));
    return Task.CompletedTask;
  }

  public static Task Accepts_thai_language_and_independent_region()
  {
    Profile thaiLanguageProfile = Profile.Create("Ada", "th-TH", "US", "dark");
    thaiLanguageProfile.Language.ShouldBe("th-TH");
    thaiLanguageProfile.Region.ShouldBe("US");

    Profile thaiRegionProfile = Profile.Create("Ada", "en-US", "TH", "dark");
    thaiRegionProfile.Region.ShouldBe("TH");
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace_region()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "en-US", "   ", "dark"));
    return Task.CompletedTask;
  }

  public static Task Rejects_region_with_trailing_junk()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "en-US", "US asdf", "dark"));
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace_theme()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "en-US", "US", "   "));
    return Task.CompletedTask;
  }

  public static Task Rejects_unknown_theme()
  {
    Should.Throw<ArgumentException>(() => Profile.Create("Ada", "en-US", "US", "neon"));
    return Task.CompletedTask;
  }

  public static Task Accepts_displayName_at_max_length()
  {
    string maxLengthName = new('a', Profile.DisplayNameMaxLength);
    Profile profile = Profile.Create(maxLengthName, "en-US", "US", "dark");
    profile.DisplayName.ShouldBe(maxLengthName);
    return Task.CompletedTask;
  }

  public static Task Rejects_displayName_over_max_length()
  {
    string tooLongName = new('a', Profile.DisplayNameMaxLength + 1);
    Should.Throw<ArgumentOutOfRangeException>(() => Profile.Create(tooLongName, "en-US", "US", "dark"));
    return Task.CompletedTask;
  }

  public static Task Create_with_fixed_id_Should_use_that_id()
  {
    ProfileId fixedProfileId = ProfileId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
    Profile profile = Profile.Create(fixedProfileId, "Member", "en-US", "US", "system");

    profile.Id.ShouldBe(fixedProfileId);
    profile.DisplayName.ShouldBe("Member");
    profile.Language.ShouldBe("en-US");
    profile.Region.ShouldBe("US");
    profile.Theme.ShouldBe("system");
    profile.Notifications.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Create_with_empty_id_Should_throw()
  {
    Should.Throw<ArgumentException>(() =>
      Profile.Create(default, "Member", "en-US", "US", "system"));
    return Task.CompletedTask;
  }
}

internal class Rename
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Rename>();

  public static Task Updates_display_name()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.Rename("Grace Hopper");
    profile.DisplayName.ShouldBe("Grace Hopper");
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.Rename("   "));
    return Task.CompletedTask;
  }

  public static Task Rejects_displayName_over_max_length()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    string tooLongName = new('a', Profile.DisplayNameMaxLength + 1);
    Should.Throw<ArgumentOutOfRangeException>(() => profile.Rename(tooLongName));
    return Task.CompletedTask;
  }
}

internal class SetLanguage
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetLanguage>();

  public static Task Updates_language()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.SetLanguage("fr-FR");
    profile.Language.ShouldBe("fr-FR");
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetLanguage("   "));
    return Task.CompletedTask;
  }

  public static Task Rejects_language_with_trailing_junk()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetLanguage("en-US asdfasdf"));
    return Task.CompletedTask;
  }

  public static Task Accepts_thai()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.SetLanguage("th-TH");
    profile.Language.ShouldBe("th-TH");
    return Task.CompletedTask;
  }
}

internal class SetRegion
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetRegion>();

  public static Task Updates_region()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.SetRegion("FR");
    profile.Region.ShouldBe("FR");
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetRegion("   "));
    return Task.CompletedTask;
  }

  public static Task Rejects_region_with_trailing_junk()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetRegion("US asdf"));
    return Task.CompletedTask;
  }

  public static Task Accepts_thai()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.SetRegion("TH");
    profile.Region.ShouldBe("TH");
    return Task.CompletedTask;
  }
}

internal class SetTheme
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetTheme>();

  public static Task Updates_theme()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.SetTheme("light");
    profile.Theme.ShouldBe("light");
    return Task.CompletedTask;
  }

  public static Task Rejects_whitespace()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetTheme("   "));
    return Task.CompletedTask;
  }

  public static Task Rejects_unknown_theme()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    Should.Throw<ArgumentException>(() => profile.SetTheme("neon"));
    return Task.CompletedTask;
  }
}

internal class NotificationsLifecycle
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NotificationsLifecycle>();

  public static Task Enable_and_disable()
  {
    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    profile.Notifications.ShouldBeFalse();

    profile.EnableNotifications();
    profile.Notifications.ShouldBeTrue();

    profile.DisableNotifications();
    profile.Notifications.ShouldBeFalse();
    return Task.CompletedTask;
  }
}
