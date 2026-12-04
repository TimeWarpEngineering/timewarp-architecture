#region Purpose
// Query-string building shared by every IApiRequest's GetRoute implementation.
#endregion

#region Design
// Extension on IApiRequest (receiver discarded) so request contracts get this without a base
// class — contracts share this behavior through the interface extension rather than a base class.
// Values are split on ',' then re-joined so multi-value parameters serialize once per key
// ("key=a,b") rather than repeating the key; empty values are dropped entirely to keep
// generated routes canonical and cache-friendly.
// Key and each value are escaped separately, preserving the literal ',' separator.
// GetQueryString: Check for null before returning. Although in this context, queryString.ToString
// should never be null.
#endregion

namespace TimeWarp.Foundation.Features;

public static class ApiRequestExtensions
{
  public static string GetQueryString(this IApiRequest _, NameValueCollection parametersNameValueCollection)
  {
    ArgumentNullException.ThrowIfNull(parametersNameValueCollection);

    List<string> queryString = [];
    foreach (string? key in parametersNameValueCollection.AllKeys)
    {
      if (key == null) continue;
      string[] values = parametersNameValueCollection.GetValues(key) ?? Array.Empty<string>();
      IEnumerable<string> encodedValues = values
        .SelectMany(v => v.Split(','))
        .Where(v => !string.IsNullOrEmpty(v))
        .Select(Uri.EscapeDataString);
      IEnumerable<string> enumerable = encodedValues as string[] ?? encodedValues.ToArray();
      if (enumerable.Any())
      {
        queryString.Add($"{Uri.EscapeDataString(key)}={string.Join(separator: ",", enumerable)}");
      }
    }

    return string.Join(separator: "&", queryString);
  }
}
