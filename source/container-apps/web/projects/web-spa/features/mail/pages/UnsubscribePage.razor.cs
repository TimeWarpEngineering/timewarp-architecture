#region Purpose
// A visible email link opens a confirmation. Only the form POST opts out.
#endregion

namespace TimeWarp.Architecture.Features;

[Page("/Mail/Unsubscribe", Navigable = false, Description = "Confirm an email opt-out.")]
partial class UnsubscribePage;
