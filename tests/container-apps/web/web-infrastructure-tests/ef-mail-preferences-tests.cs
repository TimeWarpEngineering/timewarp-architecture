#region Purpose
// Exercise both preference keys and repeated normalized writes against the migrated mail schema.
#endregion

namespace MailPreferences_.Ef;

internal class MailPreferences_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MailPreferences_Given_>();

  public static async Task Repeated_Writes_Should_Preserve_Independent_Preferences()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    EfMailPreferences efMailPreferences = new(postgresDbContext);
    const string address = "person@example.com";
    const string variant = " PERSON@Example.com ";
    await efMailPreferences.OptOutAsync(variant);
    await efMailPreferences.OptOutAsync(address);
    (await efMailPreferences.IsOptedOutAsync(address)).ShouldBeTrue();
    (await efMailPreferences.IsSuppressedAsync(variant)).ShouldBeFalse();
    await efMailPreferences.SuppressAsync(address);
    await efMailPreferences.SuppressAsync(variant);
    (await efMailPreferences.IsSuppressedAsync(variant)).ShouldBeTrue();
    (await efMailPreferences.IsOptedOutAsync(variant)).ShouldBeTrue();
    await efMailPreferences.SuppressAsync("other@example.com");
    (await efMailPreferences.IsOptedOutAsync("other@example.com")).ShouldBeFalse();
    (await postgresDbContext.Set<Dictionary<string, object>>("MailPreference").CountAsync()).ShouldBe(3);
  }
}
