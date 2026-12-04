#region Purpose
// Exercises Enumeration: lookup, ambiguity, comparison, and JSON.
#endregion

#region Design
// NameCodeCollision: one member's Name is another member's alternate code, so FromString would
// be order-dependent.
#endregion

namespace TimeWarp.Architecture.Foundation.Domain.Tests;

internal sealed class Color : Enumeration
{
  public static readonly Color RedColor = new(1, "Red", ["R", "FF0000"]);
  public static readonly Color GreenColor = new(2, "Green", ["G"]);
  public static readonly Color BlueColor = new(3, "Blue", null);

  private Color(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed class DuplicateValue : Enumeration
{
  public static readonly DuplicateValue FirstDuplicateValue = new(1, "First", null);
  public static readonly DuplicateValue SecondDuplicateValue = new(1, "Second", null);

  private DuplicateValue(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed class NameCodeCollision : Enumeration
{
  public static readonly NameCodeCollision AlphaNameCodeCollision = new(1, "Alpha", ["Beta"]);
  public static readonly NameCodeCollision BetaNameCodeCollision = new(2, "Beta", null);

  private NameCodeCollision(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed class SharedCode : Enumeration
{
  public static readonly SharedCode AlphaSharedCode = new(1, "Alpha", ["X"]);
  public static readonly SharedCode BetaSharedCode = new(2, "Beta", ["X"]);

  private SharedCode(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed class SelfCode : Enumeration
{
  public static readonly SelfCode AlphaSelfCode = new(1, "Alpha", ["Alpha", "A"]);

  private SelfCode(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed class Shade : Enumeration
{
  public static readonly Shade DarkShade = new(1, "Dark", null);

  private Shade(int value, string name, IReadOnlyList<string>? alternateCodes)
    : base(value, name, alternateCodes) { }
}

internal sealed record Swatch(Color PrimaryColor, Color? AccentColor, Dictionary<Color, int> Counts);

internal class GetAll
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetAll>();

  public static Task Returns_all_static_fields()
  {
    Enumeration.GetAll<Color>().ToList().Count.ShouldBe(3);
    return Task.CompletedTask;
  }

  public static Task Returns_members_in_declaration_order()
  {
    Enumeration.GetAll<Color>().ShouldBe([Color.RedColor, Color.GreenColor, Color.BlueColor]);
    return Task.CompletedTask;
  }

  public static Task Returns_the_cached_member_set()
  {
    Enumeration.GetAll<Color>().ShouldBeSameAs(Enumeration.GetAll<Color>());
    return Task.CompletedTask;
  }

  public static Task Result_cannot_be_mutated_through_a_cast()
  {
    (Enumeration.GetAll<Color>() as IList<Color>)!.IsReadOnly.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class FromValue
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FromValue>();

  public static Task Returns_match_for_valid_value()
  {
    Enumeration.FromValue<Color>(1).ShouldBe(Color.RedColor);
    return Task.CompletedTask;
  }

  public static Task Throws_InvalidOperationException_for_invalid_value()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromValue<Color>(99));
    return Task.CompletedTask;
  }
}

internal class TryFrom
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryFrom>();

  public static Task TryFromValue_returns_member_or_false()
  {
    Enumeration.TryFromValue(2, out Color? greenColor).ShouldBeTrue();
    greenColor.ShouldBe(Color.GreenColor);
    Enumeration.TryFromValue(99, out Color? missingColor).ShouldBeFalse();
    missingColor.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task TryFromName_is_ordinal()
  {
    Enumeration.TryFromName("Blue", out Color? blueColor).ShouldBeTrue();
    blueColor.ShouldBe(Color.BlueColor);
    Enumeration.TryFromName("blue", out Color? _).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task TryFromString_matches_name_or_code()
  {
    Enumeration.TryFromString("R", out Color? redColor).ShouldBeTrue();
    redColor.ShouldBe(Color.RedColor);
    Enumeration.TryFromString("nope", out Color? _).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class Ambiguity
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Ambiguity>();

  public static Task Duplicate_value_throws()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromValue<DuplicateValue>(1))
      .Message.ShouldContain("value 1");
    return Task.CompletedTask;
  }

  public static Task Name_equal_to_another_members_code_throws()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromString<NameCodeCollision>("Beta"))
      .Message.ShouldContain("'Beta'");
    return Task.CompletedTask;
  }

  public static Task Shared_alternate_code_throws()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.GetAll<SharedCode>().ToList())
      .Message.ShouldContain("alternate code 'X'");
    return Task.CompletedTask;
  }

  public static Task Name_equal_to_own_code_is_allowed()
  {
    Enumeration.FromString<SelfCode>("Alpha").ShouldBe(SelfCode.AlphaSelfCode);
    Enumeration.FromString<SelfCode>("A").ShouldBe(SelfCode.AlphaSelfCode);
    return Task.CompletedTask;
  }
}

internal class FromName
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FromName>();

  public static Task Returns_match_for_valid_name()
  {
    Enumeration.FromName<Color>("Green").ShouldBe(Color.GreenColor);
    return Task.CompletedTask;
  }

  public static Task Throws_InvalidOperationException_for_invalid_name()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromName<Color>("Magenta"));
    return Task.CompletedTask;
  }
}

internal class FromAlternateCode
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FromAlternateCode>();

  public static Task Returns_match_for_valid_code()
  {
    Enumeration.FromAlternateCode<Color>("FF0000").ShouldBe(Color.RedColor);
    return Task.CompletedTask;
  }

  public static Task Throws_InvalidOperationException_for_invalid_code()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromAlternateCode<Color>("ZZ"));
    return Task.CompletedTask;
  }
}

internal class FromString
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FromString>();

  public static Task Returns_match_by_name()
  {
    Enumeration.FromString<Color>("Blue").ShouldBe(Color.BlueColor);
    return Task.CompletedTask;
  }

  public static Task Returns_match_by_alternate_code()
  {
    Enumeration.FromString<Color>("G").ShouldBe(Color.GreenColor);
    return Task.CompletedTask;
  }

  public static Task Throws_InvalidOperationException_for_invalid_input()
  {
    Should.Throw<InvalidOperationException>(() => Enumeration.FromString<Color>("nope"));
    return Task.CompletedTask;
  }
}

internal class CompareTo
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompareTo>();

  public static Task Orders_by_value()
  {
    Color.RedColor.CompareTo(Color.BlueColor).ShouldBeLessThan(0);
    Color.BlueColor.CompareTo(Color.RedColor).ShouldBeGreaterThan(0);
    Color.RedColor.CompareTo(Color.RedColor).ShouldBe(0);
    return Task.CompletedTask;
  }

  public static Task Null_sorts_first()
  {
    Color.RedColor.CompareTo(null).ShouldBeGreaterThan(0);
    return Task.CompletedTask;
  }

  public static Task Throws_ArgumentException_for_non_enumeration()
  {
    Should.Throw<ArgumentException>(() => Color.RedColor.CompareTo("not an enumeration"));
    return Task.CompletedTask;
  }
}

internal class Comparison_Operators
{
  internal static Color? Missing() => Enumeration.TryFromValue(99, out Color? missingColor) ? missingColor : null;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Comparison_Operators>();

  public static Task Generic_CompareTo_orders_by_value()
  {
    IComparable<Enumeration> redComparable = Color.RedColor;
    redComparable.CompareTo(Color.BlueColor).ShouldBeLessThan(0);
    redComparable.CompareTo(null).ShouldBeGreaterThan(0);
    return Task.CompletedTask;
  }

  public static Task Relational_operators_order_by_value()
  {
    (Color.RedColor < Color.BlueColor).ShouldBeTrue();
    (Color.BlueColor > Color.RedColor).ShouldBeTrue();
    (Color.RedColor <= Enumeration.FromValue<Color>(1)).ShouldBeTrue();
    (Color.RedColor >= Color.BlueColor).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Null_sorts_first()
  {
    Color? noneColor = Missing();
    Color? alsoNoneColor = Missing();
    (noneColor < Color.RedColor).ShouldBeTrue();
    (Color.RedColor > noneColor).ShouldBeTrue();
    (noneColor <= alsoNoneColor).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Sorts_with_default_comparer()
  {
    new[] { Color.BlueColor, Color.RedColor, Color.GreenColor }.Order().ShouldBe([Color.RedColor, Color.GreenColor, Color.BlueColor]);
    return Task.CompletedTask;
  }
}

internal class Equality_Operators
{
  private static Color? Missing() => Comparison_Operators.Missing();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Equality_Operators>();

  public static Task Same_member_is_equal()
  {
    (Color.RedColor == Enumeration.FromValue<Color>(1)).ShouldBeTrue();
    (Color.RedColor != Color.BlueColor).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Same_value_different_type_is_not_equal()
  {
    Enumeration redEnumeration = Color.RedColor;
    Enumeration darkEnumeration = Shade.DarkShade;
    (redEnumeration == darkEnumeration).ShouldBeFalse();
    redEnumeration.Equals(darkEnumeration).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Null_handling()
  {
    Color? noneColor = Missing();
    Color? alsoNoneColor = Missing();
    (noneColor == alsoNoneColor).ShouldBeTrue();
    (Color.RedColor == noneColor).ShouldBeFalse();
    (noneColor != Color.RedColor).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task IEquatable_equals_by_value_and_type()
  {
    IEquatable<Enumeration> redEquatable = Color.RedColor;
    redEquatable.Equals(Color.RedColor).ShouldBeTrue();
    redEquatable.Equals(Shade.DarkShade).ShouldBeFalse();
    redEquatable.Equals(null).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class Json_Round_Trip
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Json_Round_Trip>();

  private static readonly JsonSerializerOptions JsonSerializerOptions = new() { Converters = { new EnumerationJsonConverterFactory() } };

  public static Task Writes_member_name()
  {
    JsonSerializer.Serialize(Color.GreenColor, JsonSerializerOptions).ShouldBe("\"Green\"");
    return Task.CompletedTask;
  }

  public static Task Round_trips_a_dto_including_null_and_dictionary_keys()
  {
    Swatch swatch = new(Color.RedColor, null, new Dictionary<Color, int> { [Color.BlueColor] = 3 });

    string json = JsonSerializer.Serialize(swatch, JsonSerializerOptions);
    json.ShouldBe("{\"PrimaryColor\":\"Red\",\"AccentColor\":null,\"Counts\":{\"Blue\":3}}");

    Swatch roundTrippedSwatch = JsonSerializer.Deserialize<Swatch>(json, JsonSerializerOptions)!;
    roundTrippedSwatch.PrimaryColor.ShouldBeSameAs(Color.RedColor);
    roundTrippedSwatch.AccentColor.ShouldBeNull();
    roundTrippedSwatch.Counts[Color.BlueColor].ShouldBe(3);
    return Task.CompletedTask;
  }

  public static Task Unknown_name_fails_closed()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Color>("\"Magenta\"", JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Name_read_is_case_sensitive()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Color>("\"red\"", JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Numeric_token_fails_closed()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Color>("1", JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Object_token_fails_closed()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Color>("{\"Value\":1,\"Name\":\"Red\"}", JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Unknown_dictionary_key_fails_closed()
  {
    Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Dictionary<Color, int>>("{\"Magenta\":1}", JsonSerializerOptions));
    return Task.CompletedTask;
  }
}

internal class Equals_And_GetHashCode
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Equals_And_GetHashCode>();

  public static Task Same_value_is_equal()
  {
    Color.RedColor.Equals(Color.RedColor).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Different_value_is_not_equal()
  {
    Color.RedColor.Equals(Color.BlueColor).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Different_type_is_not_equal()
  {
    Color.RedColor.Equals("Red").ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Null_is_not_equal()
  {
    Color.RedColor.Equals(null).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Same_value_has_same_hash_code()
  {
    Color.RedColor.GetHashCode().ShouldBe(Color.RedColor.GetHashCode());
    return Task.CompletedTask;
  }
}

internal class ToStringTests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ToStringTests>();

  public static Task Returns_name()
  {
    Color.GreenColor.ToString().ShouldBe("Green");
    return Task.CompletedTask;
  }
}

internal class Constructor
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Constructor>();

  public static Task Sets_properties()
  {
    Color.RedColor.Value.ShouldBe(1);
    Color.RedColor.Name.ShouldBe("Red");
    Color.RedColor.AlternateCodes.ShouldBe(new[] { "R", "FF0000" });
    return Task.CompletedTask;
  }

  public static Task AlternateCodes_defaults_to_empty_when_null()
  {
    Color.BlueColor.AlternateCodes.Count.ShouldBe(0);
    return Task.CompletedTask;
  }
}
