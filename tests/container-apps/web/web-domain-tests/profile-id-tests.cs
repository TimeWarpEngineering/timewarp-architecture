#region Purpose
// ProfileId mint, From, and JSON reject an empty guid and round-trip a real one.
#endregion

namespace ProfileId_;

internal class Mint
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Mint>();

  public static Task Returns_non_empty_id()
  {
    ProfileId profileId = ProfileId.New();
    profileId.Value.ShouldNotBe(Guid.Empty);
    profileId.IsEmpty.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Returns_distinct_ids()
  {
    ProfileId profileId = ProfileId.New();
    ProfileId bProfileId = ProfileId.New();
    profileId.ShouldNotBe(bProfileId);
    return Task.CompletedTask;
  }
}

internal class From
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<From>();

  public static Task Accepts_non_empty_guid()
  {
    Guid value = Guid.CreateVersion7();
    ProfileId profileId = ProfileId.From(value);
    profileId.Value.ShouldBe(value);
    return Task.CompletedTask;
  }

  public static Task Rejects_empty_guid()
  {
    Should.Throw<ArgumentException>(() => ProfileId.From(Guid.Empty));
    return Task.CompletedTask;
  }
}

internal class Json
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Json>();

  public static Task Serializes_as_plain_guid_string()
  {
    ProfileId profileId = ProfileId.New();
    string json = JsonSerializer.Serialize(profileId);
    json.ShouldBe($"\"{profileId.Value}\"");
    return Task.CompletedTask;
  }

  public static Task Round_trips_new_id()
  {
    ProfileId originalProfileId = ProfileId.New();
    string json = JsonSerializer.Serialize(originalProfileId);
    ProfileId restoredProfileId = JsonSerializer.Deserialize<ProfileId>(json);
    restoredProfileId.ShouldBe(originalProfileId);
    return Task.CompletedTask;
  }

  public static Task Deserialize_empty_guid_throws()
  {
    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<ProfileId>($"\"{Guid.Empty}\""));
    return Task.CompletedTask;
  }
}
