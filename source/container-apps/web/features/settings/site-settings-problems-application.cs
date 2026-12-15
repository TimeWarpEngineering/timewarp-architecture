#region Purpose
// SharedProblemDetails factories for the settings slice handlers.
#endregion

#region Design
// Slice-local so other product slices do not take a TWA0009 dependency on Settings.Application.
// Unavailable is 503 when the store read returns null — since task 254 the read seeds an empty
// store, so null only means the schema is not migrated yet (Postgres 42P01; see
// SeedOnReadSiteSettingsStore), a transient state a retry clears, never a 500.
// Concurrency conflict is 409 on stale Version.
// NotOnChecklist is 400 when a mark names an id that is not showing: unknown, or its condition
// is already false. The row is left unchanged.
// NotDismissable is 400 when a mark names a row that is showing but may not be marked intended:
// it stays until its condition clears (task 615). Nothing is stored.
// AdministratorsOnlyNeedsMicrosoft365 is 400 when a save would set PasskeyAudience
// AdministratorsOnly while Microsoft 365 sign-in is not offered: everyone who is not an
// administrator would have no way to sign in. Its Type is the public contract constant
// UpdateSiteSettings.AdministratorsOnlyNeedsMicrosoft365ProblemType so clients and tests can tell
// it from other 400s.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

internal static class SiteSettingsProblems
{
  public static SharedProblemDetails Unavailable() => new()
  {
    Title = "Site settings unavailable",
    Status = 503,
    Detail = "The site settings table is not migrated yet. Retry after database migrations finish."
  };

  public static SharedProblemDetails ConcurrencyConflict() => new()
  {
    Title = "Concurrency conflict",
    Status = 409,
    Detail = "Site settings were updated by someone else. Reload and retry."
  };

  public static SharedProblemDetails AdministratorsOnlyNeedsMicrosoft365() => new()
  {
    Type = TimeWarp.Architecture.Features.Settings.UpdateSiteSettings.AdministratorsOnlyNeedsMicrosoft365ProblemType,
    Title = "Microsoft 365 sign-in is required",
    Status = 400,
    Detail = "Offer Microsoft 365 sign-in before limiting passkeys to administrators, or nobody else can sign in."
  };

  public static SharedProblemDetails NotOnChecklist() => new()
  {
    Title = "Not on the checklist",
    Status = 400,
    Detail = "That sign-in state is not on the checklist."
  };

  public static SharedProblemDetails NotDismissable() => new()
  {
    Title = "Cannot be marked intended",
    Status = 400,
    Detail = "That setup item stays until it is fixed. It cannot be marked intended."
  };
}
