#region Purpose
// Neutralize spreadsheet formulas in CSV text without rewriting numeric values.
#endregion

#region Design
// A CSV cell whose text begins with =, @, tab, or CR is prefixed with an apostrophe.
// A leading + or - is prefixed only when the remainder is not an ASCII number, so a Thai
// phone number and a negative number stay as written. Excel string cells are not formulas
// and do not use this prefix. Restore undoes a prefix this method would have added. A value
// that was already an apostrophe plus a dangerous tail is ambiguous with that round trip.
#endregion

namespace TimeWarp.Architecture.Documents;

public static class CsvFormula
{
  public static string Neutralize(string? value)
  {
    if (string.IsNullOrEmpty(value) || !NeedsPrefix(value))
    {
      return value ?? "";
    }

    return "'" + value;
  }

  public static string Restore(string? value)
  {
    if (string.IsNullOrEmpty(value) || value[0] != '\'')
    {
      return value ?? "";
    }

    string rest = value[1..];
    return NeedsPrefix(rest) ? rest : value;
  }

  public static bool NeedsPrefix(string value)
  {
    ArgumentNullException.ThrowIfNull(value);
    if (value.Length == 0)
    {
      return false;
    }

    char first = value[0];
    if (first is '=' or '@' or '\t' or '\r')
    {
      return true;
    }

    if (first is '+' or '-')
    {
      return !IsAsciiNumber(value.AsSpan(1));
    }

    return false;
  }

  private static bool IsAsciiNumber(ReadOnlySpan<char> value)
  {
    if (value.IsEmpty)
    {
      return false;
    }

    bool sawDigit = false;
    bool sawDot = false;
    foreach (char character in value)
    {
      if (character is >= '0' and <= '9')
      {
        sawDigit = true;
        continue;
      }

      if (character == '.' && !sawDot)
      {
        sawDot = true;
        continue;
      }

      return false;
    }

    return sawDigit;
  }
}
