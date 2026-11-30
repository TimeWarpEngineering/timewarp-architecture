#region Purpose
// Canonical JSON for a non-secret form snapshot and a copy of that JSON onto a working object.
#endregion

#region Design
// Task 544. The contract serializer is the same one FormPrefillScope uses for its baseline,
// so a stored baseline compares equal to the page's snapshot. Sets are sorted so two equal
// sets do not look different because HashSet enumerated in another order. CopyOnto writes
// settable properties and does not record agent marks.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>JSON helpers for <see cref="FormDraftState"/> snapshots.</summary>
public static class FormDraftJson
{
  /// <summary>Serializes <paramref name="model"/> with the contract serializer.</summary>
  public static string Of(object model)
  {
    ArgumentNullException.ThrowIfNull(model);
    return JsonSerializer.Serialize(model, model.GetType(), ContractSerializationDefaults.Options);
  }

  /// <summary>Sorted JSON array of the strings.</summary>
  public static string OfStrings(IEnumerable<string> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    string[] sorted = values.OrderBy(value => value, StringComparer.Ordinal).ToArray();
    return JsonSerializer.Serialize(sorted, ContractSerializationDefaults.Options);
  }

  /// <summary>Sorted JSON array of the guid texts.</summary>
  public static string OfGuids(IEnumerable<Guid> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    string[] sorted = values
      .Select(value => value.ToString("D"))
      .OrderBy(value => value, StringComparer.Ordinal)
      .ToArray();
    return JsonSerializer.Serialize(sorted, ContractSerializationDefaults.Options);
  }

  /// <summary>Reads a string array written by <see cref="OfStrings"/> or <see cref="OfGuids"/>.</summary>
  public static string[] ReadStrings(string json)
  {
    ArgumentNullException.ThrowIfNull(json);
    return JsonSerializer.Deserialize<string[]>(json, ContractSerializationDefaults.Options) ?? [];
  }

  /// <summary>Copies settable properties from <paramref name="json"/> onto <paramref name="target"/>.</summary>
  public static void CopyOnto(object target, string json)
  {
    ArgumentNullException.ThrowIfNull(target);
    ArgumentNullException.ThrowIfNull(json);
    object? source = JsonSerializer.Deserialize(json, target.GetType(), ContractSerializationDefaults.Options);
    if (source is null)
    {
      return;
    }

    foreach (PropertyInfo property in target.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
    {
      if (property.GetMethod is null || property.SetMethod is null || property.GetMethod.GetParameters().Length > 0)
      {
        continue;
      }

      property.SetValue(target, property.GetValue(source));
    }
  }
}
