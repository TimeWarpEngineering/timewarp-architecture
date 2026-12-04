#region Purpose
// NavigationHistory keeps every visited address newest first, without RouteState's truncation.
#endregion

#region Design
// No services: a TestNavigationManager raises LocationChanged on NavigateTo, and the history is
// built over it directly. The cases are the ones the feedback page path relies on: the start
// address is recorded, a repeat visit keeps the pages between, a same-page navigation is not
// added twice, and the cap drops the oldest entry.
#endregion

namespace NavigationHistory_;

[TestTag("Unit")]
internal class NavigationHistory_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NavigationHistory_Should_>();

  public static Task Record_The_Start_Address()
  {
    TestNavigationManager testNavigationManager = new();
    using NavigationHistory navigationHistory = new(testNavigationManager);
    navigationHistory.Visits.ShouldBe(["http://localhost/"]);
    return Task.CompletedTask;
  }

  public static Task Keep_The_Pages_Between_Two_Visits_To_One_Page()
  {
    TestNavigationManager testNavigationManager = new();
    using NavigationHistory navigationHistory = new(testNavigationManager);
    testNavigationManager.NavigateTo("/Counter");
    testNavigationManager.NavigateTo("/Feedback");
    testNavigationManager.NavigateTo("/Weather");
    testNavigationManager.NavigateTo("/Feedback");

    navigationHistory.Visits.ShouldBe(
    [
      "http://localhost/Feedback",
      "http://localhost/Weather",
      "http://localhost/Feedback",
      "http://localhost/Counter",
      "http://localhost/",
    ]);
    return Task.CompletedTask;
  }

  public static Task Not_Add_A_Same_Page_Navigation_Twice()
  {
    TestNavigationManager testNavigationManager = new();
    using NavigationHistory navigationHistory = new(testNavigationManager);
    testNavigationManager.NavigateTo("/Counter");
    testNavigationManager.NavigateTo("/Counter");
    navigationHistory.Visits.ShouldBe(["http://localhost/Counter", "http://localhost/"]);
    return Task.CompletedTask;
  }

  public static Task Drop_The_Oldest_Past_The_Cap()
  {
    TestNavigationManager testNavigationManager = new();
    using NavigationHistory navigationHistory = new(testNavigationManager);
    for (int page = 0; page < NavigationHistory.MaxVisits; page++)
    {
      testNavigationManager.NavigateTo($"/Page{page}");
    }

    navigationHistory.Visits.Count().ShouldBe(NavigationHistory.MaxVisits);
    navigationHistory.Visits.First().ShouldBe($"http://localhost/Page{NavigationHistory.MaxVisits - 1}");
    navigationHistory.Visits.ShouldNotContain("http://localhost/");
    return Task.CompletedTask;
  }

  public static Task Stop_Recording_When_Disposed()
  {
    TestNavigationManager testNavigationManager = new();
    NavigationHistory navigationHistory = new(testNavigationManager);
    navigationHistory.Dispose();
    testNavigationManager.NavigateTo("/Counter");
    navigationHistory.Visits.ShouldBe(["http://localhost/"]);
    return Task.CompletedTask;
  }
}
