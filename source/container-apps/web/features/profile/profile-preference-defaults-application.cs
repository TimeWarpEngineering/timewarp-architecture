#region Purpose
// Generate stable account names and supply default profile preferences.
#endregion

#region Design
// The profile page copies the response with UpdateProfile.Command.From and does not substitute
// en-US / US / system. Create-if-missing uses these same values. A row that reached the store
// with a blank preference (a write that bypassed the domain) still has to answer the form, so
// the GET and PUT response mapping fills only null or whitespace. A real stored code is kept.
// Hash UUID bytes in network order, as in PostgreSQL uuid_send. List order is part of the
// stored name format. A name helps support find a record and never identifies it uniquely.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Application;

public static class ProfilePreferenceDefaults
{
  public static Profile Create(ProfileId profileId, string? registeredName = null)
  {
    string? trimmed = registeredName?.Trim();
    bool registered = trimmed is { Length: > 0 and <= Profile.DisplayNameMaxLength };
    string name = registered ? trimmed! : Generate(PrincipalId.From(profileId.Value));
    var profile = Profile.Create(profileId, name, Language, Region, Theme);
    profile.Rename(name, registered ? ProfileNameSource.Registered : ProfileNameSource.Generated);
    return profile;
  }

  private static readonly string[] Colors =
    ["Amber", "Blue", "Coral", "Gold", "Green", "Indigo", "Jade", "Lemon", "Lilac", "Mint", "Olive", "Orange", "Purple", "Red", "Silver", "Violet"];
  private static readonly string[] Animals =
    ["Badger", "Dolphin", "Eagle", "Falcon", "Zebra", "Gecko", "Heron", "Koala", "Otter", "Owl", "Panda", "Penguin", "Rabbit", "Toucan", "Tiger", "Turtle"];

  public static string Generate(PrincipalId principalId)
  {
    byte[] hash = System.Security.Cryptography.SHA256.HashData(principalId.Value.ToByteArray(bigEndian: true));
    int number = 1000 + ((hash[2] * 256 + hash[3]) % 9000);
    return FormattableString.Invariant($"{Colors[hash[0] % Colors.Length]} {Animals[hash[1] % Animals.Length]} {number}");
  }

  public const string Language = "en-US";
  public const string Region = "US";
  public const string Theme = "system";

  public static string OrLanguage(string? language) =>
    string.IsNullOrWhiteSpace(language) ? Language : language;

  public static string OrRegion(string? region) =>
    string.IsNullOrWhiteSpace(region) ? Region : region;

  public static string OrTheme(string? theme) =>
    string.IsNullOrWhiteSpace(theme) ? Theme : theme;
}
