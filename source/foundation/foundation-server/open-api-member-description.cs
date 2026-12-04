#region Purpose
// Reads a property's [Description], falling back to the same-named property on an interface the
// declaring type implements.
#endregion

#region Design
// Contract property text lives only in System.ComponentModel.DescriptionAttribute (task 562-002);
// no XML doc comment is read. Microsoft.AspNetCore.OpenApi writes a property's own [Description]
// onto its schema, but it does not look at interfaces, and it never describes a parameter that
// OpenApiDeleteRequestBody moved to the query string. A contract that implements an I*Details
// interface keeps the shared text on the interface property, so this reader answers both: the
// property's own attribute first, then the first implemented interface that declares a property
// of that name with a non-blank [Description]. A blank attribute is no description.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiMemberDescription
{
  internal static string? Text(PropertyInfo propertyInfo)
  {
    ArgumentNullException.ThrowIfNull(propertyInfo);
    if (Own(propertyInfo) is { } own)
    {
      return own;
    }

    foreach (Type contractType in propertyInfo.DeclaringType?.GetInterfaces() ?? [])
    {
      PropertyInfo? declaredPropertyInfo = contractType.GetProperty(propertyInfo.Name);
      if (declaredPropertyInfo is not null && Own(declaredPropertyInfo) is { } inherited)
      {
        return inherited;
      }
    }

    return null;
  }

  private static string? Own(PropertyInfo propertyInfo) =>
    propertyInfo.GetCustomAttribute<DescriptionAttribute>(inherit: true)?.Description is { } text
      && !string.IsNullOrWhiteSpace(text)
      ? text
      : null;
}
