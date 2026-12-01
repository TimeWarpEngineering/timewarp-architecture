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

/// <summary>Browser-side failure from a WebAuthn passkey ceremony.</summary>
/// <param name="Name">Normalized browser error name (for example <c>NotAllowedError</c> or <c>SecurityError</c>).</param>
/// <param name="Message">Diagnostic message reported by the browser (never shown verbatim in user notifications).</param>
public sealed record PasskeyCeremonyFailure(string Name, string Message)
{
  /// <summary>Fallback error name when the browser reports no usable name.</summary>
  public const string UnknownErrorName = "UnknownError";

  /// <summary>Creates a failure with a normalized non-empty error name and non-null message.</summary>
  public static PasskeyCeremonyFailure Create(string? name, string? message) =>
    new(NormalizeErrorName(name), message ?? string.Empty);

  /// <summary>Normalizes a browser error name, replacing missing or literal <c>undefined</c> values.</summary>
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
