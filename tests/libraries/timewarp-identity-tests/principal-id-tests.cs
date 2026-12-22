#region Purpose
// PrincipalId mint, parse, ordering, and JSON reject an empty guid and round-trip a real one.
#endregion

namespace PrincipalId_;

internal class Mint
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Mint>();

  public static Task Returns_non_empty_id()
  {
    PrincipalId principalId = PrincipalId.New();
    principalId.Value.ShouldNotBe(Guid.Empty);
    principalId.IsEmpty.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Returns_distinct_ids()
  {
    PrincipalId principalId = PrincipalId.New();
    PrincipalId bPrincipalId = PrincipalId.New();
    principalId.ShouldNotBe(bPrincipalId);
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
    PrincipalId principalId = PrincipalId.From(value);
    principalId.Value.ShouldBe(value);
    return Task.CompletedTask;
  }

  public static Task Rejects_empty_guid()
  {
    Should.Throw<ArgumentException>(() => PrincipalId.From(Guid.Empty));
    return Task.CompletedTask;
  }
}

internal class Json
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Json>();

  public static Task Serializes_as_plain_guid_string()
  {
    PrincipalId principalId = PrincipalId.New();
    string json = JsonSerializer.Serialize(principalId);
    json.ShouldBe($"\"{principalId.Value}\"");
    json.ShouldNotContain("Value");
    json.ShouldNotContain("IsEmpty");
    return Task.CompletedTask;
  }

  public static Task Round_trips_new_id()
  {
    PrincipalId originalPrincipalId = PrincipalId.New();
    string json = JsonSerializer.Serialize(originalPrincipalId);
    PrincipalId restoredPrincipalId = JsonSerializer.Deserialize<PrincipalId>(json);
    restoredPrincipalId.ShouldBe(originalPrincipalId);
    return Task.CompletedTask;
  }

  public static Task Deserialize_empty_string_throws()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<PrincipalId>("\"\""));
    return Task.CompletedTask;
  }

  public static Task Deserialize_empty_guid_throws()
  {
    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<PrincipalId>($"\"{Guid.Empty}\""));
    return Task.CompletedTask;
  }
}

internal class Parse
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Parse>();

  public static Task Parse_round_trips_string()
  {
    PrincipalId originalPrincipalId = PrincipalId.New();
    PrincipalId parsedPrincipalId = PrincipalId.Parse(originalPrincipalId.ToString(), provider: null);
    parsedPrincipalId.ShouldBe(originalPrincipalId);
    return Task.CompletedTask;
  }

  public static Task TryParse_accepts_valid()
  {
    PrincipalId originalPrincipalId = PrincipalId.New();
    PrincipalId.TryParse(originalPrincipalId.ToString(), provider: null, out PrincipalId resultPrincipalId).ShouldBeTrue();
    resultPrincipalId.ShouldBe(originalPrincipalId);
    return Task.CompletedTask;
  }

  public static Task TryParse_rejects_empty_guid_string()
  {
    PrincipalId.TryParse(Guid.Empty.ToString(), provider: null, out PrincipalId resultPrincipalId).ShouldBeFalse();
    resultPrincipalId.IsEmpty.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Parse_rejects_garbage()
  {
    Should.Throw<FormatException>(() => PrincipalId.Parse("not-a-guid", provider: null));
    return Task.CompletedTask;
  }
}

internal class TypeConversion
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TypeConversion>();

  public static Task Converts_from_and_to_string()
  {
    PrincipalId originalPrincipalId = PrincipalId.New();
    TypeConverter typeConverter = TypeDescriptor.GetConverter(typeof(PrincipalId));
    typeConverter.CanConvertFrom(typeof(string)).ShouldBeTrue();
    typeConverter.CanConvertTo(typeof(string)).ShouldBeTrue();

    object? fromString = typeConverter.ConvertFrom(null, CultureInfo.InvariantCulture, originalPrincipalId.ToString());
    fromString.ShouldBe(originalPrincipalId);

    object? asString = typeConverter.ConvertTo(null, CultureInfo.InvariantCulture, originalPrincipalId, typeof(string));
    asString.ShouldBe(originalPrincipalId.ToString());
    return Task.CompletedTask;
  }

  public static Task Converts_from_and_to_guid()
  {
    PrincipalId originalPrincipalId = PrincipalId.New();
    TypeConverter typeConverter = TypeDescriptor.GetConverter(typeof(PrincipalId));

    object? fromGuid = typeConverter.ConvertFrom(null, CultureInfo.InvariantCulture, originalPrincipalId.Value);
    fromGuid.ShouldBe(originalPrincipalId);

    object? asGuid = typeConverter.ConvertTo(null, CultureInfo.InvariantCulture, originalPrincipalId, typeof(Guid));
    asGuid.ShouldBe(originalPrincipalId.Value);
    return Task.CompletedTask;
  }
}

internal class Compare
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Compare>();

  public static Task Orders_by_underlying_guid()
  {
    Guid low = Guid.Parse("00000000-0000-0000-0000-000000000001");
    Guid high = Guid.Parse("00000000-0000-0000-0000-000000000002");
    PrincipalId principalId = PrincipalId.From(low);
    PrincipalId bPrincipalId = PrincipalId.From(high);

    principalId.CompareTo(bPrincipalId).ShouldBeLessThan(0);
    bPrincipalId.CompareTo(principalId).ShouldBeGreaterThan(0);
    principalId.CompareTo(principalId).ShouldBe(0);
    return Task.CompletedTask;
  }
}
