#region Purpose
// DateTimeService.NextUtcNow returns a distinct instant to each concurrent caller.
#endregion

namespace DateTimeService_;

internal class NextUtcNow_Returns
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NextUtcNow_Returns>();

  public static Task No_Duplicates()
  {
    var dateTimeService = new DateTimeService();

    var triggerManualResetEvent = new ManualResetEvent(false);
    Task<List<DateTime>>[] tasks =
      Enumerable.Range(1, 10)
      .Select(_ => Task.Run(() => GetDates(triggerManualResetEvent))).ToArray();

    Thread.Sleep(1000);
    triggerManualResetEvent.Set();

    Task.WaitAll(tasks);
    DateTime[] allDates = tasks.SelectMany(x => x.Result).ToArray();
    long ticksDifference = Math.Abs(allDates[^1].Ticks - DateTime.UtcNow.Ticks);

    IGrouping<DateTime, DateTime>[] counts =
      allDates.GroupBy(x => x)
      .Where(grouping => grouping.Count() > 1)
      .ToArray();

    counts.Length.ShouldBe(0);

    return Task.CompletedTask;

    List<DateTime> GetDates(ManualResetEvent manualResetEvent)
    {
      const int numberOfDates = 100_000;
      var result = new List<DateTime>(numberOfDates);
      manualResetEvent.WaitOne();
      for (int i = 0; i < numberOfDates; i++)
      {
        result.Add(dateTimeService.NextUtcNow());
      }

      return result;
    }
  }
}
