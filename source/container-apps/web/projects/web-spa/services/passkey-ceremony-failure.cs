#region Purpose
// Typed browser failure returned when navigator.credentials.create/get cannot complete a passkey ceremony.
#endregion

#region Design
// Task 551: carries DOMException.name and DOMException.message from web-authn.ts without a stack
// trace so callers map Name to plain-language notifications and record it on telemetry/logs.
// NormalizeErrorName prevents empty, whitespace, or literal "undefined" names from leaking into UI
// copy or span tags. Message is diagnostic context only and is never rendered in user notifications.
#endregion

namespace TimeWarp.Architecture.Services;

public sealed record PasskeyCeremonyFailure(string Name, string Message)
{
  public string? FallbackOrigin { get; init; }

  public const string UnknownErrorName = "UnknownError";

  public static PasskeyCeremonyFailure Create(string? name, string? message) =>
    new(NormalizeErrorName(name), message ?? string.Empty);

  public static string NormalizeErrorName(string? name)
  {
    if (string.IsNullOrWhiteSpace(name))
    {
      return UnknownErrorName;
    }

    string trimmed = name.Trim();
    return string.Equals(trimmed, "undefined", StringComparison.OrdinalIgnoreCase)
      ? UnknownErrorName
      : trimmed;
  }
}
