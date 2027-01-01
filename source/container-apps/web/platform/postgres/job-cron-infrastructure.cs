#region Purpose
// Find the next five-field cron occurrence in an IANA time zone.
#endregion

#region Design
// Numeric lists, ranges and steps use Sunday 0 or 7. Restricted day fields combine by OR.
// Skip nonexistent wall times and let TimeZoneInfo choose standard time in an overlap.
// Compare instants even for earlier wall minutes on the overlap day. Eight years covers
// the longest gap between leap days across a non-leap century.
#endregion

namespace TimeWarp.Architecture.Persistence;

public static class JobCron
{
  public static DateTimeOffset Next(string cron, string zone, DateTimeOffset after)
  {
    ArgumentNullException.ThrowIfNull(cron);
    var timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById(zone);
    if (!timeZoneInfo.HasIanaId) throw new ArgumentException("Expected an IANA time zone.", nameof(zone));
    string[] fields = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (fields.Length != 5) throw new FormatException("Expected five cron fields.");
    SortedSet<int> minutes = Parse(fields[0], 0, 59);
    SortedSet<int> hours = Parse(fields[1], 0, 23);
    SortedSet<int> days = Parse(fields[2], 1, 31);
    SortedSet<int> months = Parse(fields[3], 1, 12);
    SortedSet<int> weekdays = Parse(fields[4], 0, 7);
    if (weekdays.Remove(7)) weekdays.Add(0);
    DateTime start = TimeZoneInfo.ConvertTime(after, timeZoneInfo).Date;
    DateTime end = start.AddYears(8);
    for (DateTime date = start; date <= end; date = date.AddDays(1))
    {
      if (!months.Contains(date.Month)) continue;
      bool day = days.Contains(date.Day);
      bool weekday = weekdays.Contains((int)date.DayOfWeek);
      bool matches = fields[2][0] == '*' || fields[4][0] == '*' ? day && weekday : day || weekday;
      if (!matches) continue;
      foreach (int hour in hours)
      {
        foreach (int minute in minutes)
        {
          DateTime local = date.AddHours(hour).AddMinutes(minute);
          if (timeZoneInfo.IsInvalidTime(local)) continue;
          DateTimeOffset instant = TimeZoneInfo.ConvertTimeToUtc(local, timeZoneInfo);
          if (instant > after) return instant;
        }
      }
    }

    throw new FormatException("Cron has no possible occurrence.");
  }

  private static SortedSet<int> Parse(string field, int minimum, int maximum)
  {
    SortedSet<int> values = [];
    foreach (string item in field.Split(','))
    {
      string[] parts = item.Split('/');
      int step = parts.Length == 1 ? 1 : Number(parts[1]);
      string[] range = parts[0].Split('-');
      bool all = parts[0] == "*";
      int first = all ? minimum : Number(range[0]);
      int last = range.Length == 2 ? Number(range[1]) : all || parts.Length == 2 ? maximum : first;
      if (parts.Length > 2 || range.Length > 2 || (all && range.Length != 1) ||
          first < minimum || last > maximum || last < first || step < 1 || step > maximum + 1)
      {
        throw new FormatException("Invalid cron range or step.");
      }

      for (int value = first; value <= last; value += step) values.Add(value);
    }

    return values;
  }

  private static int Number(string value) => int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
}
