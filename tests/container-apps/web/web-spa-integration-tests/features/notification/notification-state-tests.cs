#region Purpose
// NotificationState: one shape (Title/Body), dedupe, visible cap, navigation clear, and Success auto-dismiss.
#endregion

#region Design
// Rules 2–4 through the real SPA pipeline (session-shared Aspire host, per-test
// SpaTestScope). Dedupe is exercised both ways a failure reaches the region: the page path
// (ReportProblem action) and the handler path (ProblemDetailsNotification published on
// IPublisher<ClientPipeline>) — the same problem must yield one bar. Navigation drives the
// existing RouteState.ChangeRoute action into TestNavigationManager so the
// NavigationListener's LocationChanged hook is the thing under test, not a direct Clear.
// Auto-dismiss is deterministic: ExpireMessages takes the clock value, so the test passes a
// future instant instead of sleeping.
// CleanUpOnce: Session-owned: the Jaribu session hook disposes SpaSessionFixture; do not dispose here.
#endregion

namespace NotificationState_;

using static TimeWarp.Architecture.Features.NotificationState;

[TestTag("Integration")]
internal class Should
{
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should>();

  public static async Task SetupOnce()
  {
    SpaSessionFixture = await SessionFixture.GetAsync<SpaSessionFixture>();
    AspireSpaTestApplication = new AspireSpaTestApplication(SpaSessionFixture.Inner);
  }

  public static Task CleanUpOnce()
  {
    SpaSessionFixture = null;
    AspireSpaTestApplication = null;
    return Task.CompletedTask;
  }

  private static SharedProblemDetails AlreadyOnThisAccount() =>
    new()
    {
      Status = 409,
      Title = "Already on this account",
      Detail = "This passkey is already on this account."
    };

  public static async Task Put_Problem_Title_And_Detail_In_Title_And_Body()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    await spaTestScope.Send(new ReportProblemActionSet.Action(AlreadyOnThisAccount()));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(1);
    notificationState.Messages[0].MessageBarIntent.ShouldBe(MessageBarIntent.Error);
    notificationState.Messages[0].Title.ShouldBe("Already on this account");
    notificationState.Messages[0].Body.ShouldBe("This passkey is already on this account.");
    notificationState.Messages[0].AutoDismissAt.ShouldBeNull();
  }

  public static async Task Drop_Body_When_Detail_Repeats_Title()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    await spaTestScope.Send
    (
      new ReportProblemActionSet.Action
      (
        new SharedProblemDetails { Status = 400, Title = "Passkey rejected.", Detail = "passkey rejected." }
      )
    );

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(1);
    notificationState.Messages[0].Title.ShouldBe("Passkey rejected.");
    notificationState.Messages[0].Body.ShouldBeNull();
  }

  public static async Task Render_The_Same_Problem_Once_When_Reported_By_Page_And_Handler()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    await spaTestScope.Send(new ReportProblemActionSet.Action(AlreadyOnThisAccount()));
    IPublisher<ClientPipeline> publisher =
      spaTestScope.ServiceProvider.GetRequiredService<IPublisher<ClientPipeline>>();
    await publisher.Publish(new ProblemDetailsNotification(AlreadyOnThisAccount()));
    await spaTestScope.Send(new ReportProblemActionSet.Action(AlreadyOnThisAccount()));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(1);
    notificationState.Messages[0].Title.ShouldBe("Already on this account");
  }

  public static async Task Keep_Distinct_Messages_And_Cap_The_Visible_Stack()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    for (int i = 1; i <= MaxVisible + 2; i++)
    {
      await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Error, $"Failure {i}"));
    }

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(MaxVisible + 2);
    notificationState.VisibleMessages.Count.ShouldBe(MaxVisible);
    notificationState.HiddenCount.ShouldBe(2);
    notificationState.VisibleMessages[^1].Title.ShouldBe($"Failure {MaxVisible + 2}");
    notificationState.VisibleMessages[0].Title.ShouldBe("Failure 3");
  }

  public static async Task Clear_Errors_When_The_Route_Changes()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationListener navigationListener = spaTestScope.ServiceProvider.GetRequiredService<NavigationListener>();

    await spaTestScope.Send(new ReportProblemActionSet.Action(AlreadyOnThisAccount()));
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(1);

    await spaTestScope.Send(new RouteState.ChangeRouteActionSet.Action("/Counter"));
    await navigationListener.LastDispatch;

    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldBeEmpty();
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/Counter");
  }

  public static async Task Auto_Dismiss_Success_But_Keep_Errors()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    DateTimeOffset before = DateTimeOffset.UtcNow;

    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Success, "Passkey added."));
    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Error, "Passkey rejected."));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    NotificationMessage successNotificationMessage = notificationState.Messages.Single(notificationMessage => notificationMessage.MessageBarIntent == MessageBarIntent.Success);
    successNotificationMessage.Title.ShouldBe("Passkey added.");
    successNotificationMessage.AutoDismissAt.ShouldNotBeNull();
    successNotificationMessage.AutoDismissAt.Value.ShouldBeGreaterThanOrEqualTo(before + SuccessAutoDismissInterval);
    notificationState.NextExpiry.ShouldBe(successNotificationMessage.AutoDismissAt);

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(DateTimeOffset.UtcNow));
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(2);

    await spaTestScope.Send
    (
      new ExpireMessagesActionSet.Action(successNotificationMessage.AutoDismissAt.Value + TimeSpan.FromSeconds(1))
    );
    notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(1);
    notificationState.Messages[0].MessageBarIntent.ShouldBe(MessageBarIntent.Error);
    notificationState.NextExpiry.ShouldBeNull();

    await spaTestScope.Send(new DismissMessageActionSet.Action(notificationState.Messages[0].Id));
    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldBeEmpty();
  }
}
