#region Purpose
// Source-generated JSON type info for every web-spa TimeWarp.State state, so a State DevTools
// snapshot of any of them serializes without reflection.
#endregion

#region Design
// Task 484: analyzer TWS0013 (TimeWarp.State 12.0.0-beta.17) requires each state that telemetry
// snapshots serialize to be listed on a JsonSerializerContext in this project. web-spa references
// TimeWarp.State.Telemetry, so every state is listed here. A new state adds one [JsonSerializable]
// line here; the analyzer's code fix writes it. A state in a template-flag feature folder sits in
// the same template symbol as that folder's template.json exclude (grpc: Superheros, api: WeatherForecasts).
//
// The context is public so web-server (prerender and InteractiveServer stores) can wire it too.
// Both DevTools snapshot registrations (Program.AddStateDevToolsExportAsync and
// WebServerStateDevTools.AddExport) use StateJsonContext.Default first and fall back to the
// reflection resolver only for a state not listed here, such as a TimeWarp.State.Plus state.
// Task 544: program.cs assigns this context to TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver
// so PersistentStatePostProcessor can write FormDraftState. FormDraftState is the web-spa
// [PersistentState] state (session storage).
// JsonSerializable: contracts nest same-named types such as Response and Item. Each one gets
// its own TypeInfoPropertyName, or source generation keeps only the first (SYSLIB1031).
#endregion

namespace TimeWarp.Architecture.Web.Spa;

[JsonSerializable(typeof(AgentLinksState))]
[JsonSerializable(typeof(AgentSurfaceState))]
[JsonSerializable(typeof(AnalyticsState))]
[JsonSerializable(typeof(ApplicationState))]
[JsonSerializable(typeof(AskReferenceState))]
[JsonSerializable(typeof(AskTagState))]
[JsonSerializable(typeof(AuthorizationState))]
[JsonSerializable(typeof(ChatState))]
[JsonSerializable(typeof(CommandPaletteState))]
[JsonSerializable(typeof(CounterState))]
[JsonSerializable(typeof(CredentialsState))]
[JsonSerializable(typeof(DesignSystemState))]
#if postgres
[JsonSerializable(typeof(FeedbackAdminState))]
[JsonSerializable(typeof(JobsState))]
[JsonSerializable(typeof(ListJobs.Response), TypeInfoPropertyName = "ListJobsResponse")]
[JsonSerializable(typeof(FeedbackState))]
#endif
[JsonSerializable(typeof(FormDraftEntry))]
[JsonSerializable(typeof(FormDraftState))]
[JsonSerializable(typeof(Dictionary<string, FormDraftEntry>))]
[JsonSerializable(typeof(FormSuggestionState))]
[JsonSerializable(typeof(NotificationState))]
[JsonSerializable(typeof(PrincipalState))]
[JsonSerializable(typeof(TimeWarp.Architecture.Features.Admin.DirectorySync.DirectoryState))]
[JsonSerializable(typeof(TimeWarp.Architecture.Features.Admin.Mail.MailState))]
[JsonSerializable(typeof(TimeWarp.Architecture.Features.Developer.MailExplorerState))]
[JsonSerializable(typeof(TimeWarp.Architecture.Features.Admin.Mail.ReadMail.Response), TypeInfoPropertyName = "ReadMailResponse")]
[JsonSerializable(typeof(TimeWarp.Architecture.Features.Admin.Mail.SendTestMail.Response), TypeInfoPropertyName = "SendTestMailResponse")]
[JsonSerializable(typeof(ProfileState))]
[JsonSerializable(typeof(RoleState))]
[JsonSerializable(typeof(ScreenshotState))]
[JsonSerializable(typeof(SignInState))]
[JsonSerializable(typeof(SiteSettingsState))]
#if grpc
[JsonSerializable(typeof(SuperheroState))]
#endif
[JsonSerializable(typeof(UnsavedChangesState))]
[JsonSerializable(typeof(UserChatTargetState))]
#if api
[JsonSerializable(typeof(WeatherForecastsState))]
#endif
[JsonSerializable(typeof(ChatTargetState))]
[JsonSerializable(typeof(GetProfile.Response), TypeInfoPropertyName = "GetProfileResponse")]
[JsonSerializable(typeof(GetRole.Response), TypeInfoPropertyName = "GetRoleResponse")]
[JsonSerializable(typeof(GetSiteSettings.Response), TypeInfoPropertyName = "GetSiteSettingsResponse")]
#if postgres
[JsonSerializable(typeof(GetFeedback.Response), TypeInfoPropertyName = "GetFeedbackResponse")]
[JsonSerializable(typeof(SubmitFeedback.Response), TypeInfoPropertyName = "SubmitFeedbackResponse")]
[JsonSerializable(typeof(ListFeedback.Item), TypeInfoPropertyName = "ListFeedbackItem")]
[JsonSerializable(typeof(ListMyFeedback.Item), TypeInfoPropertyName = "ListMyFeedbackItem")]
[JsonSerializable(typeof(IReadOnlyList<ListFeedback.Item>), TypeInfoPropertyName = "ListFeedbackItems")]
[JsonSerializable(typeof(IReadOnlyList<ListMyFeedback.Item>), TypeInfoPropertyName = "ListMyFeedbackItems")]
#endif
public sealed partial class StateJsonContext : JsonSerializerContext;
