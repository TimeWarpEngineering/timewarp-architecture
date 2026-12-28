#region Purpose
// The admin and filer feedback actions dispatched headless against a scripted API, asserting
// what lands in FeedbackAdminState.
#endregion

#region Design
// C-create in-proc ServiceProvider (same shape as SignInSpa): a scripted IWebServerApiService
// answers per request type. States are re-read from the Store after Send (clone-on-dispatch
// replaces instances). Covers the filter-to-query path, mutations storing the returned item,
// reply and note outcomes, the non-revealing 404, paging (a filter change resets Page),
// opening another item clearing the previous one, a failed fetch clearing the rows, and the
// Sort (SetSort lands on the query and resets Page), and the owner display
// name reaching state on list rows and on the open item (kept after a mutation).
#endregion

namespace FeedbackAdminState_;

[TestTag("Integration")]
internal class FeedbackAdminActions_Should_
{
  private static readonly FeedbackItemId SampleFeedbackItemId = FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackAdminActions_Should_>();

  public static async Task Fetch_Sends_The_Current_Filter_And_Stores_The_Page()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListFeedback.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query =>
    {
      seenQuery = query;
      return ListFeedback.GetMockResponseFactory()(query);
    });

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(FeedbackStatus.Planned, FeedbackKind.BugReport, includeClosed: true));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());

    seenQuery.ShouldNotBeNull();
    seenQuery.FeedbackStatus.ShouldBe(FeedbackStatus.Planned);
    seenQuery.FeedbackKind.ShouldBe(FeedbackKind.BugReport);
    seenQuery.IncludeClosed.ShouldBeTrue();
    seenQuery.FeedbackSeverity.ShouldBeNull();
    seenQuery.Search.ShouldBeNull();
    seenQuery.Page.ShouldBe(1);
    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.Items.ShouldNotBeNull();
    feedbackAdminState.Items.Count.ShouldBe(2);
    feedbackAdminState.TotalCount.ShouldBe(2);
  }

  public static async Task Search_Is_Trimmed_Onto_The_Query_And_Blank_Clears_It()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListFeedback.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query =>
    {
      seenQuery = query;
      return ListFeedback.GetMockResponseFactory()(query);
    });

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(null, null, includeClosed: false, search: "  acme  "));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.ShouldNotBeNull().Search.ShouldBe("acme");
    spaTestScope.Store.GetState<FeedbackAdminState>().Search.ShouldBe("acme");

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(null, null, includeClosed: false, search: "   "));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.Search.ShouldBeNull();
    spaTestScope.Store.GetState<FeedbackAdminState>().Search.ShouldBeNull();
  }

  public static async Task Owner_Display_Name_Lands_In_State_For_Rows_And_The_Open_Item()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    PrincipalId namedPrincipalId = PrincipalId.New();
    PrincipalId unnamedPrincipalId = PrincipalId.New();
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query => new ListFeedback.Response(
      2,
      [
        new ListFeedback.Item(FeedbackItemId.New(), namedPrincipalId, FeedbackKind.BugReport, FeedbackStatus.New, "Named", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, "Ada Lovelace"),
        new ListFeedback.Item(FeedbackItemId.New(), unnamedPrincipalId, FeedbackKind.BugReport, FeedbackStatus.New, "Unnamed", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch),
      ],
      query.Page,
      query.PageSize));
    adminSpa.ScriptedApiService.Answer<GetFeedbackForAdmin.Query>(query => new GetFeedbackForAdmin.Response(FeedbackAdminView.Sample(query.FeedbackItemId)));
    adminSpa.ScriptedApiService.Answer<AddFeedbackNote.Command>(command => new AddFeedbackNote.Response(FeedbackAdminView.Sample(command.FeedbackItemId)));

    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.Items.ShouldNotBeNull().Select(static item => item.OwnerDisplayName).ShouldBe(["Ada Lovelace", null]);
    feedbackAdminState.Items.Select(static item => item.OwnerPrincipalId).ShouldBe([namedPrincipalId, unnamedPrincipalId]);

    await spaTestScope.Send(new FeedbackAdminState.OpenFeedbackForAdminActionSet.Action(SampleFeedbackItemId));
    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldNotBeNull().OwnerDisplayName.ShouldBe("Ada Lovelace");

    await spaTestScope.Send(new FeedbackAdminState.AddFeedbackNoteActionSet.Action(SampleFeedbackItemId, "Checked"));
    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldNotBeNull().OwnerDisplayName.ShouldBe("Ada Lovelace");
  }

  public static async Task ChangeStatus_Stores_The_Returned_Item()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<ChangeFeedbackStatus.Command>(command =>
      new ChangeFeedbackStatus.Response(FeedbackAdminView.Sample(SampleFeedbackItemId, command.FeedbackStatus), filerEmailed: true));

    await spaTestScope.Send(new FeedbackAdminState.ChangeFeedbackStatusActionSet.Action(SampleFeedbackItemId, FeedbackStatus.Completed));

    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldNotBeNull().FeedbackStatus.ShouldBe(FeedbackStatus.Completed);
  }

  public static async Task Reply_And_Note_Report_Independent_Outcomes()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<ReplyToFeedback.Command>(_ => new ReplyToFeedback.Response(FeedbackAdminView.Sample(SampleFeedbackItemId), filerEmailed: false));
    adminSpa.ScriptedApiService.Problem<AddFeedbackNote.Command>(new SharedProblemDetails { Status = 400, Title = "Invalid note" });

    ApiOutcome replyApiOutcome = await ApiDispatch<FeedbackAdminState.ReplyToFeedbackActionSet.Action>.Run(
      () => spaTestScope.Send(new FeedbackAdminState.ReplyToFeedbackActionSet.Action(SampleFeedbackItemId, "Thanks")).AsTask());
    ApiOutcome noteApiOutcome = await ApiDispatch<FeedbackAdminState.AddFeedbackNoteActionSet.Action>.Run(
      () => spaTestScope.Send(new FeedbackAdminState.AddFeedbackNoteActionSet.Action(SampleFeedbackItemId, "x")).AsTask());

    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    replyApiOutcome.ShouldBe(ApiOutcome.Succeeded);
    noteApiOutcome.ShouldBe(ApiOutcome.Failed);
    feedbackAdminState.CurrentFeedbackAdminView.ShouldNotBeNull();
  }

  public static async Task Open_Of_A_Missing_Item_Sets_A_Non_Revealing_Error()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Problem<GetFeedbackForAdmin.Query>(new SharedProblemDetails { Status = 404, Title = "Not found" });

    await spaTestScope.Send(new FeedbackAdminState.OpenFeedbackForAdminActionSet.Action(SampleFeedbackItemId));

    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.CurrentFeedbackAdminView.ShouldBeNull();
    feedbackAdminState.LoadError.ShouldBe("This feedback item is not available.");
  }

  public static async Task Filter_Change_Resets_Page_And_Paging_Flags_Follow_The_Total()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListFeedback.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query =>
    {
      seenQuery = query;
      return new ListFeedback.Response(totalCount: (2 * query.PageSize) + 1, [], query.Page, query.PageSize);
    });

    await spaTestScope.Send(new FeedbackAdminState.SetPageActionSet.Action(2));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.ShouldNotBeNull().Page.ShouldBe(2);
    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.HasPreviousPage.ShouldBeTrue();
    feedbackAdminState.HasNextPage.ShouldBeTrue();

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(null, FeedbackKind.BugReport, includeClosed: false));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.Page.ShouldBe(1);
    spaTestScope.Store.GetState<FeedbackAdminState>().HasPreviousPage.ShouldBeFalse();
  }

  public static async Task Sort_Dispatch_Carries_SortBy_And_Direction_And_Resets_Page()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListFeedback.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query =>
    {
      seenQuery = query;
      return new ListFeedback.Response(totalCount: (2 * query.PageSize) + 1, [], query.Page, query.PageSize);
    });

    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.ShouldNotBeNull().SortByFeedbackListSortColumn.ShouldBe(FeedbackListSortColumn.FiledAt);
    seenQuery.SortDescending.ShouldBeTrue();

    await spaTestScope.Send(new FeedbackAdminState.SetPageActionSet.Action(2));
    await spaTestScope.Send(new FeedbackAdminState.SetSortActionSet.Action(FeedbackListSortColumn.Title, sortDescending: false));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());

    seenQuery.SortByFeedbackListSortColumn.ShouldBe(FeedbackListSortColumn.Title);
    seenQuery.SortDescending.ShouldBeFalse();
    seenQuery.Page.ShouldBe(1);
    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.SortByFeedbackListSortColumn.ShouldBe(FeedbackListSortColumn.Title);
    feedbackAdminState.SortDescending.ShouldBeFalse();

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(null, FeedbackKind.BugReport, includeClosed: false));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.SortByFeedbackListSortColumn.ShouldBe(FeedbackListSortColumn.Title, "a filter change keeps the sort");
  }

  public static async Task Severity_Filter_Reaches_The_Query_And_SetSeverity_Stores_The_Item()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    ListFeedback.Query? seenQuery = null;
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query =>
    {
      seenQuery = query;
      return ListFeedback.GetMockResponseFactory()(query);
    });
    adminSpa.ScriptedApiService.Answer<SetFeedbackSeverity.Command>(command =>
    {
      FeedbackAdminView feedbackAdminView = FeedbackAdminView.Sample(command.FeedbackItemId);
      return new SetFeedbackSeverity.Response(feedbackAdminView);
    });

    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(
      null, null, includeClosed: true, FeedbackSeverity.Unset));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    seenQuery.ShouldNotBeNull().FeedbackSeverity.ShouldBe(FeedbackSeverity.Unset);

    await spaTestScope.Send(new FeedbackAdminState.SetFeedbackSeverityActionSet.Action(SampleFeedbackItemId, FeedbackSeverity.High));
    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldNotBeNull().FeedbackItemId.ShouldBe(SampleFeedbackItemId);
  }

  public static async Task Failed_Fetch_Clears_The_Rows_And_Sets_A_List_Error()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<ListFeedback.Query>(query => ListFeedback.GetMockResponseFactory()(query));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());
    spaTestScope.Store.GetState<FeedbackAdminState>().Items.ShouldNotBeNull();

    adminSpa.ScriptedApiService.Problem<ListFeedback.Query>(new SharedProblemDetails { Status = 500, Title = "Boom" });
    await spaTestScope.Send(new FeedbackAdminState.SetFilterActionSet.Action(FeedbackStatus.Planned, null, includeClosed: false));
    await spaTestScope.Send(new FeedbackAdminState.FetchFeedbackListActionSet.Action());

    FeedbackAdminState feedbackAdminState = spaTestScope.Store.GetState<FeedbackAdminState>();
    feedbackAdminState.Items.ShouldBeNull();
    feedbackAdminState.TotalCount.ShouldBe(0);
    feedbackAdminState.ListLoadError.ShouldNotBeNull();
  }

  [Input(false)]
  [Input(true)]
  public static async Task Open_Of_Another_Item_Clears_The_Previous_One_When_It_Fails(bool throws)
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<GetFeedbackForAdmin.Query>(query => new GetFeedbackForAdmin.Response(FeedbackAdminView.Sample(query.FeedbackItemId)));
    await spaTestScope.Send(new FeedbackAdminState.OpenFeedbackForAdminActionSet.Action(SampleFeedbackItemId));
    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldNotBeNull();

    adminSpa.ScriptedApiService.Answer<GetFeedbackForAdmin.Query>(_ => FailedOpen(throws));
    await spaTestScope.Send(new FeedbackAdminState.OpenFeedbackForAdminActionSet.Action(FeedbackItemId.New()));

    spaTestScope.Store.GetState<FeedbackAdminState>().CurrentFeedbackAdminView.ShouldBeNull();
    spaTestScope.Store.GetState<FeedbackAdminState>().LoadError.ShouldNotBeNullOrEmpty();
  }

  [Input(false)]
  [Input(true)]
  public static async Task Failed_Filer_Open_Clears_The_Previous_Item_And_Thread(bool throws)
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    adminSpa.ScriptedApiService.Answer<GetFeedback.Query>(query => GetFeedback.GetMockResponseFactory()(query));
    await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(SampleFeedbackItemId));
    spaTestScope.Store.GetState<FeedbackState>().CurrentResponse.ShouldNotBeNull();

    adminSpa.ScriptedApiService.Answer<GetFeedback.Query>(_ => FailedOpen(throws));
    await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(FeedbackItemId.New()));

    FeedbackState feedbackState = spaTestScope.Store.GetState<FeedbackState>();
    feedbackState.CurrentResponse.ShouldBeNull();
    feedbackState.CurrentActivity.ShouldBeEmpty();
    feedbackState.LoadError.ShouldNotBeNullOrEmpty();
  }

  [Input(false)]
  [Input(true)]
  public static async Task Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact(bool fails)
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo($"/Feedback/{SampleFeedbackItemId}?view=thread#reply");
    adminSpa.ScriptedApiService.Answer<GetFeedback.Query>(query => GetFeedback.GetMockResponseFactory()(query));
    await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(SampleFeedbackItemId));
    AgentCallOutcome agentCallOutcome = spaTestScope.ServiceProvider.GetRequiredService<AgentCallOutcome>();

    FeedbackItemId otherFeedbackItemId = FeedbackItemId.New();
    if (fails)
    {
      adminSpa.ScriptedApiService.Answer<GetFeedback.Query>(_ => FailedOpen(false));
    }

    object? result = await agentCallOutcome.CaptureAsync(async () =>
      await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(otherFeedbackItemId)));

    FeedbackState feedbackState = spaTestScope.Store.GetState<FeedbackState>();
    feedbackState.LoadError.ShouldBeNull();
    feedbackState.CurrentResponse.ShouldNotBeNull().FeedbackItemId.ShouldBe(SampleFeedbackItemId);
    feedbackState.CurrentFeedbackStatus.ShouldBe(FeedbackStatus.UnderReview);
    feedbackState.CurrentActivity.Count.ShouldBe(2);
    if (fails)
    {
      NotificationState.NotificationMessage notificationMessage = spaTestScope.Store.GetState<NotificationState>().Messages.ShouldHaveSingleItem();
      notificationMessage.MessageBarIntent.ShouldBe(MessageBarIntent.Error);
      notificationMessage.Title.ShouldBe("Boom");
      result.ShouldBeOfType<FeedbackState.OpenFeedbackActionSet.OpenFailed>().Error.ShouldBe("This feedback item is not available.");
    }
    else
    {
      result.ShouldBeOfType<GetFeedback.Response>().FeedbackItemId.ShouldBe(otherFeedbackItemId);
    }
  }

  private static SharedProblemDetails FailedOpen(bool throws) =>
    throws ? throw new System.Net.Http.HttpRequestException("Connection lost") : new SharedProblemDetails { Status = 500, Title = "Boom" };

  public static async Task Palette_List_Command_Opens_The_Feedback_Page()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    CommandPaletteRow commandPaletteRow = new("List my feedback", "", CommandPaletteRowKind.Command, "Feedback.ListMyFeedback");

    await CommandPaletteRunner.RunAsync(commandPaletteRow, spaTestScope.Store, PageAgentScope.FromNavigation(navigationManager), ActionRoster.All, CancellationToken.None);

    navigationManager.ToBaseRelativePath(navigationManager.Uri).ShouldBe("Feedback");

    int requests = 0;
    adminSpa.ScriptedApiService.Answer<ListMyFeedback.Query>(_ =>
    {
      requests++;
      return new ListMyFeedback.Response([], emailCopyAvailable: false);
    });
    await CommandPaletteRunner.RunAsync(commandPaletteRow, spaTestScope.Store, PageAgentScope.FromNavigation(navigationManager), ActionRoster.All, CancellationToken.None);
    requests.ShouldBe(1);
  }

  public static async Task Late_List_Answer_Leaves_The_Chosen_Address_Alone()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Feedback");
    adminSpa.ScriptedApiService.Answer<ListMyFeedback.Query>(_ =>
    {
      navigationManager.NavigateTo("/Counter");
      return new ListMyFeedback.Response([], emailCopyAvailable: false);
    });

    await spaTestScope.Send(new FeedbackState.ListMyFeedbackActionSet.Action());

    spaTestScope.Store.GetState<FeedbackState>().FilingsLoaded.ShouldBeTrue();
    navigationManager.ToBaseRelativePath(navigationManager.Uri).ShouldBe("Counter");
  }

  public static async Task Late_Item_Answer_Leaves_The_Chosen_Address_Alone()
  {
    using AdminSpa adminSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(adminSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo($"/Feedback/{SampleFeedbackItemId}");
    adminSpa.ScriptedApiService.Answer<GetFeedback.Query>(query =>
    {
      navigationManager.NavigateTo("/Counter");
      return GetFeedback.GetMockResponseFactory()(query);
    });

    await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(SampleFeedbackItemId));

    spaTestScope.Store.GetState<FeedbackState>().CurrentResponse.ShouldNotBeNull();
    navigationManager.ToBaseRelativePath(navigationManager.Uri).ShouldBe("Counter");
  }

  private sealed class AdminSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedApiService ScriptedApiService { get; } = new();

    public AdminSpa()
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedApiService);
      serviceCollection.AddScoped<AuthenticationStateProvider, SignedInAuthenticationStateProvider>();
      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class ScriptedApiService : TimeWarp.Architecture.Services.IWebServerApiService
  {
    private readonly Dictionary<Type, Func<IApiRequest, object>> Answers = [];

    public void Answer<TRequest>(Func<TRequest, object> answer) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = apiRequest => answer((TRequest)apiRequest);

    public void Problem<TRequest>(SharedProblemDetails sharedProblemDetails) where TRequest : IApiRequest =>
      Answers[typeof(TRequest)] = _ => sharedProblemDetails;

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      if (!Answers.TryGetValue(apiRequest.GetType(), out Func<IApiRequest, object>? answer))
      {
        throw new InvalidOperationException($"No scripted response for {apiRequest.GetType()}.");
      }

      return answer(apiRequest) switch
      {
        SharedProblemDetails sharedProblemDetails => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails),
        TResponse response => Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response),
        object other => throw new InvalidOperationException($"Scripted {other.GetType()} is not {typeof(TResponse)}."),
        _ => throw new InvalidOperationException("Scripted response was null.")
      };
    }
  }

  private sealed class SignedInAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
      ClaimsIdentity claimsIdentity = new([new Claim("sub", Guid.NewGuid().ToString())], authenticationType: "test");
      return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(claimsIdentity)));
    }
  }
}
