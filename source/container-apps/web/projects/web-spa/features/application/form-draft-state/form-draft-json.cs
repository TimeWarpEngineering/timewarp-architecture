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

public static class FormDraftJson
{
  public static string Of(object model)
  {
    ArgumentNullException.ThrowIfNull(model);
    return JsonSerializer.Serialize(model, model.GetType(), ContractSerializationDefaults.JsonSerializerOptions);
  }

  public static string OfStrings(IEnumerable<string> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    string[] sorted = values.OrderBy(value => value, StringComparer.Ordinal).ToArray();
    return JsonSerializer.Serialize(sorted, ContractSerializationDefaults.JsonSerializerOptions);
  }

  public static string OfGuids(IEnumerable<Guid> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    string[] sorted = values
      .Select(value => value.ToString("D"))
      .OrderBy(value => value, StringComparer.Ordinal)
      .ToArray();
    return JsonSerializer.Serialize(sorted, ContractSerializationDefaults.JsonSerializerOptions);
  }

  public static string[] ReadStrings(string json)
  {
    ArgumentNullException.ThrowIfNull(json);
    return JsonSerializer.Deserialize<string[]>(json, ContractSerializationDefaults.JsonSerializerOptions) ?? [];
  }

  public static void CopyOnto(object target, string json)
  {
    ArgumentNullException.ThrowIfNull(target);
    ArgumentNullException.ThrowIfNull(json);
    object? source = JsonSerializer.Deserialize(json, target.GetType(), ContractSerializationDefaults.JsonSerializerOptions);
    if (source is null)
    {
      return;
    }

    foreach (PropertyInfo propertyInfo in target.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
    {
      if (propertyInfo.GetMethod is null || propertyInfo.SetMethod is null || propertyInfo.GetMethod.GetParameters().Length > 0)
      {
        continue;
      }

      propertyInfo.SetValue(target, propertyInfo.GetValue(source));
    }
  }
}
