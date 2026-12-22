#region Purpose
// ProfileState keeps one GetProfile.Response. Fetch stores it. Update rebuilds it and keeps the avatar.
#endregion

#region Design
// In-proc SPA with a scripted IWebServerApiService, the same shape as the assistant-identity
// facts. No Aspire host: the store is what these facts observe. The working copy is
// UpdateProfile.Command.From on the stored response, and a DevTools snapshot of the populated
// state goes through StateJsonContext. Re-read the store after Send (clone-on-dispatch).
// A prefill stores JSON and an id in FormSuggestionState under the submit action's key.
// Confirm asks through IConfirmationService. The question
// says the draft replaces unsaved changes on the form. Apply copies only the supplied
// fields and does not move the baseline. An empty argument list and a set of unknown keys
// are not a draft. A change of principal (SessionChanged, empty when signed out) drops every
// draft; the same principal keeps them.
#endregion

namespace ProfileState_;

[TestTag("Integration")]
internal class FetchAndUpdate_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FetchAndUpdate_Should_>();

  public static async Task Fetch_Should_StoreTheWholeResponse()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);

    await spaTestScope.Send(new ProfileState.FetchProfileDataActionSet.Action());

    GetProfile.Response storedResponse = spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldNotBeNull();
    storedResponse.DisplayName.ShouldBe(profileSpa.ScriptedProfileApi.FetchedResponse.DisplayName);
    storedResponse.Email.ShouldBeNull();
    storedResponse.Language.ShouldBe("en-US");
    storedResponse.Region.ShouldBe("US");
    storedResponse.Theme.ShouldBe("system");
    storedResponse.Notifications.ShouldBeFalse();
    storedResponse.Avatar.ShouldBe(ScriptedProfileApi.FetchedAvatar);

    UpdateProfile.Command copyCommand = UpdateProfile.Command.From(storedResponse);
    copyCommand.DisplayName.ShouldBe("Ada");
    copyCommand.Language.ShouldBe("en-US");
    copyCommand.DisplayName = "draft";
    spaTestScope.Store.GetState<ProfileState>().ProfileResponse!.DisplayName.ShouldBe("Ada");

    string json = JsonSerializer.Serialize(
      spaTestScope.Store.GetState<ProfileState>(),
      StateJsonContext.Default.ProfileState);
    json.ShouldContain("Ada");
  }

  public static async Task Update_Should_KeepTheFetchedAvatar()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    await spaTestScope.Send(new ProfileState.FetchProfileDataActionSet.Action());

    await spaTestScope.Send(new ProfileState.UpdateProfileActionSet.Action(new UpdateProfile.Command
    {
      DisplayName = "typed-name",
      Email = "typed@example.com",
      Language = "en-US",
      Region = "US",
      Theme = "system",
      Notifications = false,
    }));

    GetProfile.Response storedResponse = spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldNotBeNull();
    storedResponse.DisplayName.ShouldBe("Ada Lovelace");
    storedResponse.Email.ShouldBe("ada@example.com");
    storedResponse.Language.ShouldBe("fr-FR");
    storedResponse.Region.ShouldBe("FR");
    storedResponse.Theme.ShouldBe("dark");
    storedResponse.Notifications.ShouldBeTrue();
    storedResponse.Avatar.ShouldBe(ScriptedProfileApi.FetchedAvatar);
    storedResponse.HasCustomAvatar.ShouldBeTrue();
  }

  public static async Task Update_WithNoSnapshot_Should_UseTheFallbackAvatar()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldBeNull();

    await spaTestScope.Send(new ProfileState.UpdateProfileActionSet.Action(new UpdateProfile.Command
    {
      DisplayName = "typed-name",
      Language = "en-US",
      Region = "US",
      Theme = "system",
    }));

    GetProfile.Response storedResponse = spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldNotBeNull();
    storedResponse.DisplayName.ShouldBe("Ada Lovelace");
    storedResponse.Avatar.ShouldBe(ProfileState.FallbackAvatar);
    storedResponse.HasCustomAvatar.ShouldBeFalse();
  }

  public static async Task Suggestion_Should_StoreClearAndAsk()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    string form = FormSuggestionState.KeyFor(typeof(ProfileState.UpdateProfileActionSet.Action));

    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Ada"}"""));
    FormSuggestion storedFormSuggestion = spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldNotBeNull();
    storedFormSuggestion.Json.ShouldContain("Ada");
    string firstId = storedFormSuggestion.Id.ShouldNotBeNull();
    storedFormSuggestion.Accepted.ShouldBeFalse();
    spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldBeNull();

    profileSpa.RecordingConfirmation.Answer = true;
    await spaTestScope.Send(new FormSuggestionState.ConfirmFormSuggestionActionSet.Action(form, "profile"));
    storedFormSuggestion = spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldNotBeNull();
    storedFormSuggestion.Accepted.ShouldBeTrue();
    storedFormSuggestion.Id.ShouldBe(firstId);
    profileSpa.RecordingConfirmation.Title.ShouldBe("Replace unsaved edits?");
    profileSpa.RecordingConfirmation.Message.ShouldBe(
      "An agent drafted new profile values. Applying them replaces unsaved changes on this form.");
    profileSpa.RecordingConfirmation.ConfirmLabel.ShouldBe("Apply draft");
    profileSpa.RecordingConfirmation.CancelLabel.ShouldBe("Keep mine");

    await spaTestScope.Send(new FormSuggestionState.ClearFormSuggestionActionSet.Action(form, firstId));
    spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldBeNull();

    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Grace"}"""));
    profileSpa.RecordingConfirmation.Answer = false;
    await spaTestScope.Send(new FormSuggestionState.ConfirmFormSuggestionActionSet.Action(form, "profile"));
    spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldBeNull();

    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Ada"}"""));
    firstId = spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldNotBeNull().Id;
    profileSpa.RecordingConfirmation.Answer = true;
    profileSpa.RecordingConfirmation.During = async () =>
      await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Grace"}"""));
    await spaTestScope.Send(new FormSuggestionState.ConfirmFormSuggestionActionSet.Action(form, "profile"));
    storedFormSuggestion = spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldNotBeNull();
    storedFormSuggestion.Accepted.ShouldBeFalse();
    storedFormSuggestion.Json.ShouldContain("Grace");
    storedFormSuggestion.Id.ShouldNotBe(firstId);

    await spaTestScope.Send(new FormSuggestionState.ClearFormSuggestionActionSet.Action(form, firstId));
    spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldNotBeNull().Json.ShouldContain("Grace");
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action("Other.Form", """{"name":"x"}"""));
    await spaTestScope.Send(new FormSuggestionState.ClearFormSuggestionActionSet.Action(form, storedFormSuggestion.Id));
    spaTestScope.Store.GetState<FormSuggestionState>().For(form).ShouldBeNull();
    spaTestScope.Store.GetState<FormSuggestionState>().For("Other.Form").ShouldNotBeNull();
  }

  public static async Task Suggestion_Should_Drop_When_PrincipalChanges()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    string form = FormSuggestionState.KeyFor(typeof(ProfileState.UpdateProfileActionSet.Action));

    await spaTestScope.Send(new FormSuggestionState.SessionChangedActionSet.Action("ada"));
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Ada"}"""));
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action("Other.Form", """{"name":"x"}"""));

    await spaTestScope.Send(new FormSuggestionState.SessionChangedActionSet.Action("ada"));
    spaTestScope.Store.GetState<FormSuggestionState>().Suggestions.Count.ShouldBe(2);

    await spaTestScope.Send(new FormSuggestionState.SessionChangedActionSet.Action(""));
    FormSuggestionState formSuggestionState = spaTestScope.Store.GetState<FormSuggestionState>();
    formSuggestionState.Suggestions.ShouldBeEmpty();
    formSuggestionState.SessionPrincipalId.ShouldBeEmpty();

    await spaTestScope.Send(new FormSuggestionState.SessionChangedActionSet.Action("ada"));
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"displayName":"Ada"}"""));
    await spaTestScope.Send(new FormSuggestionState.SessionChangedActionSet.Action("grace"));
    formSuggestionState = spaTestScope.Store.GetState<FormSuggestionState>();
    formSuggestionState.For(form).ShouldBeNull();
    formSuggestionState.SessionPrincipalId.ShouldBe("grace");
  }

  public static Task Apply_Should_CopyOnlySuppliedFields_And_LeaveTheBaseline()
  {
    UpdateProfile.Command command = new()
    {
      DisplayName = "Ada",
      Email = "ada@example.com",
      Language = "en-US",
      Region = "US",
      Theme = "system",
      Notifications = true,
    };
    string baseline = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
    Dictionary<string, string> filled = new(StringComparer.Ordinal);

    FormPrefill.TryNormalize(
      typeof(IProfileDetails),
      """{"displayName":"Grace","email":null,"nope":1}""",
      out string suggestion,
      out string? error,
      out IReadOnlyList<string> fields).ShouldBeTrue(error);
    fields.ShouldBe(["displayName", "email"]);
    suggestion.ShouldNotContain("nope");

    FormPrefill.Apply(command, suggestion, filled);
    command.DisplayName.ShouldBe("Grace");
    command.Email.ShouldBeNull();
    command.Notifications.ShouldBeTrue();
    command.Language.ShouldBe("en-US");
    JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions).ShouldNotBe(baseline);
    baseline.ShouldContain("Ada");
    FormPrefill.Matches(command, nameof(UpdateProfile.Command.DisplayName), filled["DisplayName"]).ShouldBeTrue();
    command.DisplayName = "Ada";
    FormPrefill.Matches(command, nameof(UpdateProfile.Command.DisplayName), filled["DisplayName"]).ShouldBeFalse();

    FormPrefill.TryNormalize(
      typeof(IProfileDetails),
      """{"displayName":null}""",
      out _,
      out error,
      out _).ShouldBeFalse();
    error.ShouldNotBeNull().ShouldContain("cannot be null");

    FormPrefill.TryNormalize(
      typeof(IProfileDetails),
      """{"notifications":"yes"}""",
      out _,
      out error,
      out _).ShouldBeFalse();
    error.ShouldNotBeNull().ShouldContain("boolean");

    FormPrefill.TryNormalize(
      typeof(IProfileDetails),
      "",
      out suggestion,
      out error,
      out fields).ShouldBeFalse();
    suggestion.ShouldBeEmpty();
    error.ShouldNotBeNull().ShouldContain("Accepted keys");
    error.ShouldContain("displayName");
    error.ShouldContain("email");
    error.ShouldContain("language");
    error.ShouldContain("region");
    error.ShouldContain("theme");
    error.ShouldContain("notifications");
    fields.ShouldBeEmpty();

    FormPrefill.TryNormalize(
      typeof(IProfileDetails),
      """{"nope":1}""",
      out suggestion,
      out error,
      out fields).ShouldBeFalse();
    suggestion.ShouldBeEmpty();
    error.ShouldNotBeNull().ShouldContain("Accepted keys");
    fields.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private sealed class ProfileSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedProfileApi ScriptedProfileApi { get; } = new();
    public RecordingConfirmation RecordingConfirmation { get; } = new();

    public ProfileSpa()
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.RethrowHandlerExceptions = true;
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddSingleton<IWebServerApiService>(ScriptedProfileApi);
      serviceCollection.AddSingleton<IConfirmationService>(RecordingConfirmation);
      serviceCollection.AddScoped<NavigationManager, IdleNavigationManager>();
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

  private sealed class ScriptedProfileApi : IWebServerApiService
  {
    public const string FetchedAvatar = "data:image/svg+xml;base64,fetched";

    public GetProfile.Response FetchedResponse { get; } = new(
      displayName: "Ada",
      email: null,
      language: "en-US",
      region: "US",
      theme: "system",
      notifications: false,
      avatar: FetchedAvatar,
      hasCustomAvatar: true);

    public UpdateProfile.Response UpdatedResponse { get; } = new(
      displayName: "Ada Lovelace",
      email: "ada@example.com",
      language: "fr-FR",
      region: "FR",
      theme: "dark",
      notifications: true);

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      TrackEvent.Response otherTrackedResponse = new();
      if (otherTrackedResponse is TResponse trackedResponse)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(trackedResponse);
      }

      object body = apiRequest is UpdateProfile.Command ? UpdatedResponse : FetchedResponse;
      if (body is TResponse response)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
      }

      SharedProblemDetails sharedProblemDetails = new()
      {
        Status = 500,
        Title = "No scripted response for " + typeof(TResponse).Name + ".",
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails);
    }
  }

  private sealed class RecordingConfirmation : IConfirmationService
  {
    public bool Answer { get; set; } = true;

    public Func<Task>? During { get; set; }

    public string? Title { get; private set; }

    public string? Message { get; private set; }

    public string? ConfirmLabel { get; private set; }

    public string? CancelLabel { get; private set; }

    public async Task<bool> ConfirmAsync
    (
      string title,
      string message,
      string confirmLabel,
      string cancelLabel,
      CancellationToken cancellationToken
    )
    {
      cancellationToken.ThrowIfCancellationRequested();
      Title = title;
      Message = message;
      ConfirmLabel = confirmLabel;
      CancelLabel = cancelLabel;
      if (During is not null)
      {
        await During();
      }

      return Answer;
    }
  }

  private sealed class IdleNavigationManager : NavigationManager
  {
    public IdleNavigationManager()
    {
      Initialize("http://localhost/", "http://localhost/");
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
    }
  }
}
