#region Purpose
// Registration context captured once when a credential is created: authenticator attachment plus the browser and OS family the registering request came from.
#endregion

#region Design
// three passkeys from the same provider render identically without this. Browser and
// Os are SHORT FAMILY NAMES parsed server-side ("Chrome", "Windows") — never the raw User-Agent, which
// is high-entropy and would put a tracking-grade string on every credential row and on the wire.
// Value object (record): equality by value; immutable after Create (there is no "re-register" — a
// new ceremony is a new credential). Unknown is the fail-safe for agent keys / Entra accounts / a
// request with no usable User-Agent. Family strings are trimmed and capped at MaxFamilyLength so a
// hostile UA cannot inflate a column; empty normalizes to null.
// The OpenAPI schema description and the property descriptions are the Description attributes.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Immutable registration context: attachment, browser family, OS family.")]
public sealed record RegisteredWith
{
  public const int MaxFamilyLength = 32;

  public static RegisteredWith UnknownRegisteredWith { get; } = new(AuthenticatorAttachment.Unknown, browser: null, os: null);

  public RegisteredWith(AuthenticatorAttachment authenticatorAttachment, string? browser, string? os)
  {
    if (!Enum.IsDefined(authenticatorAttachment))
    {
      throw new ArgumentOutOfRangeException(nameof(authenticatorAttachment), authenticatorAttachment, "AuthenticatorAttachment must be a defined value.");
    }

    AuthenticatorAttachment = authenticatorAttachment;
    Browser = NormalizeFamily(browser);
    Os = NormalizeFamily(os);
  }

  [System.ComponentModel.Description("Platform / cross-platform / unknown.")]
  public AuthenticatorAttachment AuthenticatorAttachment { get; }

  [System.ComponentModel.Description("Browser family (\"Chrome\", \"Safari\") or null when not captured.")]
  public string? Browser { get; }

  [System.ComponentModel.Description("OS family (\"Windows\", \"iOS\") or null when not captured.")]
  public string? Os { get; }

  [System.ComponentModel.Description("True when nothing was captured.")]
  public bool IsUnknown => AuthenticatorAttachment == AuthenticatorAttachment.Unknown && Browser is null && Os is null;

  private static string? NormalizeFamily(string? value)
  {
    if (value is null)
    {
      return null;
    }

    string trimmed = value.Trim();
    if (trimmed.Length == 0)
    {
      return null;
    }

    return trimmed.Length > MaxFamilyLength ? trimmed[..MaxFamilyLength] : trimmed;
  }
}
