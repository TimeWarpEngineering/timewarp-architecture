#region Purpose
// Supply the open-link predicate and permission list conversion for the generated mapping.
#endregion

#region Design
// The filter follows the property name and enum values. The mapping test checks the
// actual column name. The comparer snapshots the list and compares ids in ordinal order.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Infrastructure;

public sealed partial class AgentHumanLinkEntityTypeConfiguration
{
  public static string OpenLinkIndexFilter { get; } =
    $"\"{nameof(AgentHumanLink.AgentHumanLinkStatus)}\" IN ({(int)AgentHumanLinkStatus.Pending}, {(int)AgentHumanLinkStatus.Approved})";

  private static readonly ValueConverter<IReadOnlyList<string>, string> PermissionIdsValueConverter = new(
    ids => PermissionIdsToJson(ids),
    json => PermissionIdsFromJson(json));

  private static readonly ValueComparer<IReadOnlyList<string>> PermissionIdsValueComparer = new(
    (left, right) => PermissionIdsEqual(left, right),
    ids => PermissionIdsHash(ids),
    ids => ids.ToArray());

  private static string PermissionIdsToJson(IReadOnlyList<string> ids) =>
    JsonSerializer.Serialize(ids);

  private static List<string> PermissionIdsFromJson(string json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return [];
    }

    return JsonSerializer.Deserialize<List<string>>(json) ?? [];
  }

  private static bool PermissionIdsEqual(IReadOnlyList<string>? left, IReadOnlyList<string>? right)
  {
    if (ReferenceEquals(left, right))
    {
      return true;
    }

    if (left is null || right is null || left.Count != right.Count)
    {
      return false;
    }

    for (int index = 0; index < left.Count; index++)
    {
      if (!string.Equals(left[index], right[index], StringComparison.Ordinal))
      {
        return false;
      }
    }

    return true;
  }

  private static int PermissionIdsHash(IReadOnlyList<string> ids)
  {
    HashCode hashCode = new();
    foreach (string id in ids)
    {
      hashCode.Add(id, StringComparer.Ordinal);
    }

    return hashCode.ToHashCode();
  }
}
