#region Purpose
// Pure, host-free text rules for a credential row: title, context line, created text, last-used text,
// and the revoke-confirmation sentence — so CredentialList markup stays declarative and the rules are testable.
#endregion

#region Design
// Task 248-001. Title = Nickname, else provider Label, else the page's fallback ("Passkey" /
// "Microsoft 365"). Context line = provider · attachment word · "Browser on OS" (each part
// omitted when unknown — never "Unknown on Unknown"). Fingerprint is shown verbatim (8 hex, from
// the server; the SPA never sees the handle). RevokeConfirmation restates nickname/title,
// provider, created, and fingerprint so the user confirms the SAME row they see, per the parent
// task's decision. NicknameDefault is the prefill for the inline editor: the current nickname when
// renaming, else the provider name. Static + culture-explicit dates so SPA unit tests can pin the
// strings without a render host.
// Last used (task 248-002): LastUsedText is "Never used" when the server sent no stamp, else
// "Last used <relative>" — relative because the question it answers is "is this the passkey I
// actually use", where "3 minutes ago" beats an absolute stamp; beyond ~30 days the absolute date is
// more honest than "43 days ago". `now` is a parameter (the component passes UtcNow) so the buckets
// are pinned in tests; a stamp in the future (clock skew) reads as "just now". The same text is
// restated in RevokeConfirmation between created and fingerprint, so the user confirms the row's
// usage before revoking.
// Dedupe (task 250): a row whose title already IS the provider (no nickname — every Entra row, and an
// un-renamed passkey) must not repeat it. Every context part, and the confirmation's identity clause,
// drops a part that equals the rendered title or an earlier part (ordinal-ignore-case) — the rule is
// "never say the same words twice on one row", not a per-type special case. An empty context line is
// returned as "" and the row hides its <p>. AccountHint (the linked Entra account, "steve@contoso.com")
// leads the context line: for an Entra row it identifies the account alongside the tenant and fingerprint,
// while the provider is already the title. It is also restated in the confirmation so "Unlink
// Microsoft 365?" names the account being unlinked.
// LastUsedText: "Never used" or "Last used <relative>" (see RelativeTime).
// LastUsedClause: Mid-sentence form of LastUsedText: "never used" / "last used <relative>".
// RevokeConfirmation: Confirmation sentence restating title, account hint and provider (each only
// when it differs from the title), created, last used, and fingerprint.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

using static GetCredentials;

public static class CredentialRowPresenter
{
  public const string PlatformAttachmentWord = "Built-in";
  public const string CrossPlatformAttachmentWord = "Roaming";

  public static string Title(CredentialSummary credentialSummary, string fallbackLabel) =>
    !string.IsNullOrWhiteSpace(credentialSummary.Nickname) ? credentialSummary.Nickname!
    : Provider(credentialSummary, fallbackLabel);

  public static string Provider(CredentialSummary credentialSummary, string fallbackLabel) =>
    string.IsNullOrWhiteSpace(credentialSummary.Label) ? fallbackLabel : credentialSummary.Label!;

  public static string? AttachmentWord(RegisteredWith registeredWith) =>
    registeredWith.AuthenticatorAttachment switch
    {
      AuthenticatorAttachment.Platform => PlatformAttachmentWord,
      AuthenticatorAttachment.CrossPlatform => CrossPlatformAttachmentWord,
      AuthenticatorAttachment.Unknown => null,
      _ => null
    };

  public static string? ClientText(RegisteredWith registeredWith) =>
    (registeredWith.Browser, registeredWith.Os) switch
    {
      (null, null) => null,
      (var browser, null) => browser,
      (null, var os) => os,
      (var browser, var os) => $"{browser} on {os}"
    };

  public static string ContextLine(CredentialSummary credentialSummary, string fallbackLabel) =>
    string.Join(" \u00b7 ", DistinctFromTitle(credentialSummary, fallbackLabel,
    [
      credentialSummary.AccountHint,
      credentialSummary.TenantLabel,
      Provider(credentialSummary, fallbackLabel),
      AttachmentWord(credentialSummary.RegisteredWith),
      ClientText(credentialSummary.RegisteredWith)
    ]));

  private static List<string> DistinctFromTitle(CredentialSummary credentialSummary, string fallbackLabel, string?[] parts)
  {
    List<string> kept = [];
    string title = Title(credentialSummary, fallbackLabel);
    foreach (string? part in parts)
    {
      if (string.IsNullOrWhiteSpace(part)
          || string.Equals(part, title, StringComparison.OrdinalIgnoreCase)
          || kept.Contains(part, StringComparer.OrdinalIgnoreCase))
      {
        continue;
      }

      kept.Add(part);
    }

    return kept;
  }

  public static string CreatedText(CredentialSummary credentialSummary) =>
    credentialSummary.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

  public const string NeverUsedText = "Never used";

  public static string LastUsedText(CredentialSummary credentialSummary, DateTimeOffset now) =>
    credentialSummary.LastUsedAt is DateTimeOffset lastUsedAt
      ? $"Last used {RelativeTime(lastUsedAt, now)}"
      : NeverUsedText;

  private static string LastUsedClause(CredentialSummary credentialSummary, DateTimeOffset now) =>
    credentialSummary.LastUsedAt is DateTimeOffset lastUsedAt
      ? $"last used {RelativeTime(lastUsedAt, now)}"
      : "never used";

  public static string RelativeTime(DateTimeOffset at, DateTimeOffset now)
  {
    TimeSpan age = now - at;
    if (age < TimeSpan.FromMinutes(1))
    {
      return "just now";
    }

    if (age < TimeSpan.FromHours(1))
    {
      int minutes = (int)age.TotalMinutes;
      return minutes == 1 ? "1 minute ago" : $"{minutes} minutes ago";
    }

    if (age < TimeSpan.FromDays(1))
    {
      int hours = (int)age.TotalHours;
      return hours == 1 ? "1 hour ago" : $"{hours} hours ago";
    }

    if (age < TimeSpan.FromDays(30))
    {
      int days = (int)age.TotalDays;
      return days == 1 ? "yesterday" : $"{days} days ago";
    }

    return "on " + at.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
  }

  public static string NicknameDefault(CredentialSummary credentialSummary, string fallbackLabel) =>
    !string.IsNullOrWhiteSpace(credentialSummary.Nickname) ? credentialSummary.Nickname! : Provider(credentialSummary, fallbackLabel);

  public static string RevokeConfirmation(CredentialSummary credentialSummary, string fallbackLabel, string actionLabel, DateTimeOffset? now = null)
  {
    List<string> clauses =
      DistinctFromTitle(credentialSummary, fallbackLabel, [credentialSummary.AccountHint, credentialSummary.TenantLabel, Provider(credentialSummary, fallbackLabel)]);
    clauses.Add((clauses.Count == 0 ? "Created " : "created ") + CreatedText(credentialSummary));
    clauses.Add(LastUsedClause(credentialSummary, now ?? DateTimeOffset.UtcNow));
    clauses.Add($"fingerprint {credentialSummary.Fingerprint}");
    return $"{actionLabel} \u201c{Title(credentialSummary, fallbackLabel)}\u201d? "
      + string.Join(", ", clauses) + ". This cannot be undone.";
  }
}

public sealed record CredentialRename(CredentialId CredentialId, string Nickname);
