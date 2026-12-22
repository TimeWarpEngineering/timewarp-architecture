#region Purpose
// CredentialId mint, From, and JSON reject an empty guid and round-trip a real one.
#endregion

namespace CredentialId_;

internal class Mint
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Mint>();

  public static Task Returns_non_empty_id()
  {
    CredentialId credentialId = CredentialId.New();
    credentialId.Value.ShouldNotBe(Guid.Empty);
    credentialId.IsEmpty.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Returns_distinct_ids()
  {
    CredentialId credentialId = CredentialId.New();
    CredentialId bCredentialId = CredentialId.New();
    credentialId.ShouldNotBe(bCredentialId);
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
    CredentialId credentialId = CredentialId.From(value);
    credentialId.Value.ShouldBe(value);
    return Task.CompletedTask;
  }

  public static Task Rejects_empty_guid()
  {
    Should.Throw<ArgumentException>(() => CredentialId.From(Guid.Empty));
    return Task.CompletedTask;
  }
}

internal class Json
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Json>();

  public static Task Serializes_as_plain_guid_string()
  {
    CredentialId credentialId = CredentialId.New();
    string json = JsonSerializer.Serialize(credentialId);
    json.ShouldBe($"\"{credentialId.Value}\"");
    json.ShouldNotContain("Value");
    return Task.CompletedTask;
  }

  public static Task Round_trips_new_id()
  {
    CredentialId originalCredentialId = CredentialId.New();
    string json = JsonSerializer.Serialize(originalCredentialId);
    CredentialId restoredCredentialId = JsonSerializer.Deserialize<CredentialId>(json);
    restoredCredentialId.ShouldBe(originalCredentialId);
    return Task.CompletedTask;
  }

  public static Task Deserialize_empty_guid_throws()
  {
    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<CredentialId>($"\"{Guid.Empty}\""));
    return Task.CompletedTask;
  }
}

internal class Parse
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Parse>();

  public static Task Parse_and_try_parse_round_trip()
  {
    CredentialId originalCredentialId = CredentialId.New();
    CredentialId.Parse(originalCredentialId.ToString(), provider: null).ShouldBe(originalCredentialId);
    CredentialId.TryParse(originalCredentialId.ToString(), provider: null, out CredentialId resultCredentialId).ShouldBeTrue();
    resultCredentialId.ShouldBe(originalCredentialId);
    return Task.CompletedTask;
  }
}

internal class TypeConversion
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TypeConversion>();

  public static Task Converts_from_string()
  {
    CredentialId originalCredentialId = CredentialId.New();
    TypeConverter typeConverter = TypeDescriptor.GetConverter(typeof(CredentialId));
    typeConverter.ConvertFrom(null, CultureInfo.InvariantCulture, originalCredentialId.ToString()).ShouldBe(originalCredentialId);
    return Task.CompletedTask;
  }
}

internal class Compare
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Compare>();

  public static Task Orders_by_underlying_guid()
  {
    CredentialId credentialId = CredentialId.From(Guid.Parse("00000000-0000-0000-0000-000000000001"));
    CredentialId bCredentialId = CredentialId.From(Guid.Parse("00000000-0000-0000-0000-000000000002"));
    credentialId.CompareTo(bCredentialId).ShouldBeLessThan(0);
    return Task.CompletedTask;
  }
}
