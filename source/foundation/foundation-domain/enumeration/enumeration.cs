#region Purpose
// Enumeration-class base (Bogard pattern) so "enum" members can carry behavior and data.
#endregion

#region Design
// Chosen over C# enums so each member can be a full object (see CorsPolicy, which overrides
// Apply per member) and can map external-system identifiers via AlternateCodes.
//
// Member discovery: GetAll reflects over the public static fields declared on the subclass —
// members MUST be declared as public static readonly fields or lookups silently miss them.
// TWA0028 (EnumerationMemberShapeAnalyzer) makes that a build error instead of a memory rule.
//
// Cache: the member set is reflected once per subclass into MemberCache<T> (a generic static
// holder — the CLR gives each closed T its own slot, no dictionary lookup) together with
// Value / Name / alternate-code indexes, so Parse/From*/TryFrom* are dictionary hits. A snapshot
// taken while the subclass's static initializer is still running (a member field still null) is
// returned but NOT cached, so an early GetAll call from inside the subclass cannot freeze a
// partial member set.
//
// Ambiguity fails closed: building the snapshot throws InvalidOperationException when two
// members share a Value, a Name, or an alternate code, or when one member's Name equals another
// member's alternate code. FromString therefore never depends on declaration order — a malformed
// subclass is rejected on first lookup instead of resolving to whichever member came first.
//
// Equality is by Value + exact runtime type (IEquatable plus ==/!=, so `a == b` is semantic, not
// reference, equality). Comparison is by Value only (IComparable and IComparable<Enumeration>,
// plus the relational operators); null sorts before any member. Parse/From* throw rather than
// returning null so callers cannot ignore an unknown code; TryFrom* are the non-throwing forms.
//
// JSON: EnumerationJsonConverterFactory writes the Name and reads it back via TryFromName,
// failing closed (JsonException) on an unknown name or a non-string token. The converter is NOT
// registered on the contract seam by default (contracts use plain enums and carry no domain
// dependency; see the trigger in ContractSerializationDefaults). Apps register it themselves on
// their own JsonSerializerOptions where needed.
#endregion

namespace TimeWarp.Foundation.Enumerations;

public abstract class Enumeration : IComparable, IComparable<Enumeration>, IEquatable<Enumeration>
{
  protected Enumeration(int value, string name, IReadOnlyList<string>? alternateCodes)
  {
    Value = value;
    Name = name;
    AlternateCodes = alternateCodes ?? [];
  }

  public IReadOnlyList<string> AlternateCodes { get; }
  public string Name { get; }

  public int Value { get; }

  public static T FromAlternateCode<T>(string alternateCode) where T : Enumeration =>
    Parse(MemberCache<T>.Get().ByAlternateCode, alternateCode, "alternate code");

  public static T FromName<T>(string name) where T : Enumeration =>
    Parse(MemberCache<T>.Get().ByName, name, "name");

  public static T FromString<T>(string value) where T : Enumeration =>
    Parse(MemberCache<T>.Get().ByString, value, "name or alternate code");

  public static T FromValue<T>(int value) where T : Enumeration =>
    Parse(MemberCache<T>.Get().ByValue, value, "value");

  public static bool TryFromName<T>(string name, [NotNullWhen(true)] out T? result) where T : Enumeration =>
    MemberCache<T>.Get().ByName.TryGetValue(name, out result);

  public static bool TryFromString<T>(string value, [NotNullWhen(true)] out T? result) where T : Enumeration =>
    MemberCache<T>.Get().ByString.TryGetValue(value, out result);

  public static bool TryFromValue<T>(int value, [NotNullWhen(true)] out T? result) where T : Enumeration =>
    MemberCache<T>.Get().ByValue.TryGetValue(value, out result);

  public static IEnumerable<T> GetAll<T>() where T : Enumeration => MemberCache<T>.Get().AllReadOnlyCollection;

  public int CompareTo(object? obj)
  {
    if (obj is null) return 1;

    if (obj is not Enumeration otherEnumeration)
    {
      throw new ArgumentException($"Object must be of type {nameof(Enumeration)}.", nameof(obj));
    }

    return CompareTo(otherEnumeration);
  }

  public int CompareTo(Enumeration? other) => other is null ? 1 : Value.CompareTo(other.Value);

  public bool Equals(Enumeration? other) =>
    other is not null && GetType() == other.GetType() && Value == other.Value;

  public override bool Equals(object? obj) => Equals(obj as Enumeration);

  public override int GetHashCode() => Value.GetHashCode();

  public override string ToString() => Name;

  public static bool operator ==(Enumeration? leftEnumeration, Enumeration? rightEnumeration) =>
    leftEnumeration is null ? rightEnumeration is null : leftEnumeration.Equals(rightEnumeration);

  public static bool operator !=(Enumeration? leftEnumeration, Enumeration? rightEnumeration) => !(leftEnumeration == rightEnumeration);

  public static bool operator <(Enumeration? leftEnumeration, Enumeration? rightEnumeration) => Compare(leftEnumeration, rightEnumeration) < 0;

  public static bool operator <=(Enumeration? leftEnumeration, Enumeration? rightEnumeration) => Compare(leftEnumeration, rightEnumeration) <= 0;

  public static bool operator >(Enumeration? leftEnumeration, Enumeration? rightEnumeration) => Compare(leftEnumeration, rightEnumeration) > 0;

  public static bool operator >=(Enumeration? leftEnumeration, Enumeration? rightEnumeration) => Compare(leftEnumeration, rightEnumeration) >= 0;

  private static int Compare(Enumeration? leftEnumeration, Enumeration? rightEnumeration) =>
    leftEnumeration is null ? (rightEnumeration is null ? 0 : -1) : leftEnumeration.CompareTo(rightEnumeration);

  private static T Parse<TKey, T>(Dictionary<TKey, T> index, TKey key, string description)
    where TKey : notnull
    where T : Enumeration
  {
    if (index.TryGetValue(key, out T? member)) return member;

    throw new InvalidOperationException($"'{key}' is not a valid {description} in {typeof(T)}");
  }

  private sealed class Members<T> where T : Enumeration
  {
    public Members(T[] all)
    {
      AllReadOnlyCollection = new ReadOnlyCollection<T>(all);

      foreach (T member in all)
      {
        if (!ByValue.TryAdd(member.Value, member))
        {
          throw Ambiguous($"value {member.Value} is declared by both '{ByValue[member.Value].Name}' and '{member.Name}'");
        }

        if (!ByName.TryAdd(member.Name, member))
        {
          throw Ambiguous($"name '{member.Name}' is declared twice");
        }

        foreach (string code in member.AlternateCodes)
        {
          if (ByAlternateCode.TryGetValue(code, out T? owner))
          {
            if (ReferenceEquals(owner, member)) continue;
            throw Ambiguous($"alternate code '{code}' is declared by both '{owner.Name}' and '{member.Name}'");
          }

          ByAlternateCode.Add(code, member);
        }
      }

      foreach (KeyValuePair<string, T> entryKeyValuePair in ByName)
      {
        ByString.Add(entryKeyValuePair.Key, entryKeyValuePair.Value);
      }

      foreach (KeyValuePair<string, T> keyValuePair in ByAlternateCode)
      {
        if (ByString.TryGetValue(keyValuePair.Key, out T? named) && !ReferenceEquals(named, keyValuePair.Value))
        {
          throw Ambiguous($"'{keyValuePair.Key}' is the name of '{named.Name}' and an alternate code of '{keyValuePair.Value.Name}'");
        }

        ByString.TryAdd(keyValuePair.Key, keyValuePair.Value);
      }
    }

    public ReadOnlyCollection<T> AllReadOnlyCollection { get; }
    public Dictionary<string, T> ByAlternateCode { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, T> ByName { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, T> ByString { get; } = new(StringComparer.Ordinal);
    public Dictionary<int, T> ByValue { get; } = [];

    private static InvalidOperationException Ambiguous(string detail) =>
      new($"Enumeration {typeof(T)} is ambiguous: {detail}.");
  }

  private static class MemberCache<T> where T : Enumeration
  {
    private static volatile Members<T>? CachedMembers;

    public static Members<T> Get()
    {
      Members<T>? cachedMembers = CachedMembers;
      if (cachedMembers is not null) return cachedMembers;

      FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
      List<T> members = new(fields.Length);
      bool complete = true;

      foreach (FieldInfo fieldInfo in fields)
      {
        object? value = fieldInfo.GetValue(null);
        if (value is T member)
        {
          members.Add(member);
        }
        else if (value is null && typeof(T).IsAssignableFrom(fieldInfo.FieldType))
        {
          complete = false;
        }
      }

      Members<T> builtMembers = new([.. members]);
      if (complete) CachedMembers = builtMembers;

      return builtMembers;
    }
  }
}
