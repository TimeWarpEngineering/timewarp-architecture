#region Purpose
// Central mapping and telemetry recording for browser-side WebAuthn passkey ceremony failures.
#endregion

#region Design
// Task 551: every passkey action handler (SignInWithPasskey, CreateAccountWithPasskey,
// UseExistingAccountForMicrosoft365, AddPasskey, AddExistingPasskey) funnels browser failures
// through ReportAsync so notification copy, intent, Activity span attributes, and warning logs
// cannot drift across ceremonies.
// Notifications use only curated plain-language strings or the normalized DOMException.name —
// never raw browser message text, spec URLs, stack traces, or "undefined".
// NotAllowedError uses MessageBarIntent.Warning because dismissing a passkey prompt is a normal
// user action; AbortError publishes no notification bar.
// Only SecurityError signals an RP ID refusal on a related origin. Registration
// can be the first visit, so its fallback must not assume an existing passkey.
// Telemetry tags Activity.Current (started by TimeWarp.State.Telemetry TelemetryBehavior) with
// webauthn.error.name and webauthn.ceremony, and emits one warning log carrying only ceremony
// kind and error name (never challenge, credential id, or user handle).
#endregion

namespace TimeWarp.Architecture.Features.Identity;

internal enum PasskeyCeremonyKind
{
  SignIn,
  CreateAccount,
  AddPasskey,
  AddExistingPasskey,
  UseExistingAccountForMicrosoft365,
}

internal static class PasskeyCeremonyFailureReporting
{
  internal const string ErrorNameTag = "webauthn.error.name";
  internal const string CeremonyKindTag = "webauthn.ceremony";

  internal const string GenericFailureTitle = "The browser could not complete the passkey ceremony";
  internal const string NoPasskeyOnDeviceTitle = "No passkey on this device";
  internal const string NoPasskeyOnDeviceBody =
    "This device or browser offered no passkey for this site, or the prompt was dismissed. " +
    "Use the device or password manager that holds the passkey, or check that your phone's passkey provider is the one that holds it.";

  internal const string PasskeyNotSavedTitle = "Passkey was not saved";
  internal const string PasskeyNotSavedBody =
    "The prompt was dismissed or this device could not save a passkey.";

  internal const string PasskeyAlreadyExistsTitle = "Passkey already exists on this device";
  internal const string PasskeyAlreadyExistsBody =
    "This device already has a passkey for this account.";

  internal const string SecurityErrorTitle = "This address is not set up for passkeys";
  internal const string SecurityErrorBody =
    "Passkeys cannot be used at this site address because the relying party ID does not match.";

  internal static string GetCeremonyKindName(PasskeyCeremonyKind passkeyCeremonyKind) =>
    passkeyCeremonyKind switch
    {
      PasskeyCeremonyKind.SignIn => "sign-in",
      PasskeyCeremonyKind.CreateAccount => "create-account",
      PasskeyCeremonyKind.AddPasskey => "add-passkey",
      PasskeyCeremonyKind.AddExistingPasskey => "add-existing-passkey",
      PasskeyCeremonyKind.UseExistingAccountForMicrosoft365 => "use-existing-account-for-microsoft-365",
      _ => "unknown"
    };

  internal static OutcomeNotification? ToNotification
  (
    PasskeyCeremonyKind passkeyCeremonyKind,
    PasskeyCeremonyFailure passkeyCeremonyFailure
  )
  {
    ArgumentNullException.ThrowIfNull(passkeyCeremonyFailure);
    string errorName = PasskeyCeremonyFailure.NormalizeErrorName(passkeyCeremonyFailure.Name);
    bool isCreateCeremony = passkeyCeremonyKind is PasskeyCeremonyKind.CreateAccount or PasskeyCeremonyKind.AddPasskey;

    return errorName switch
    {
      "AbortError" => null,
      "SecurityError" when passkeyCeremonyFailure.FallbackOrigin is { } origin =>
        new OutcomeNotification
        (
          MessageBarIntent.Warning,
          "Try the original sign-in address",
          isCreateCeremony
            ? $"To create a passkey in this browser, try {origin}."
            : $"If this browser cannot use your passkey here, sign in at {origin} with the same passkey."
        ),
      "NotAllowedError" when !isCreateCeremony => new OutcomeNotification
      (
        MessageBarIntent.Warning,
        NoPasskeyOnDeviceTitle,
        NoPasskeyOnDeviceBody
      ),
      "NotAllowedError" => new OutcomeNotification
      (
        MessageBarIntent.Warning,
        PasskeyNotSavedTitle,
        PasskeyNotSavedBody
      ),
      "InvalidStateError" when isCreateCeremony => new OutcomeNotification
      (
        MessageBarIntent.Warning,
        PasskeyAlreadyExistsTitle,
        PasskeyAlreadyExistsBody
      ),
      "SecurityError" => new OutcomeNotification
      (
        MessageBarIntent.Error,
        SecurityErrorTitle,
        SecurityErrorBody
      ),
      _ => new OutcomeNotification
      (
        MessageBarIntent.Error,
        GenericFailureTitle,
        $"Browser error: {errorName}."
      )
    };
  }

  internal static async Task ReportAsync
  (
    PasskeyCeremonyKind passkeyCeremonyKind,
    PasskeyCeremonyFailure passkeyCeremonyFailure,
    ILogger logger,
    IPublisher<ClientPipeline> publisher,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(passkeyCeremonyFailure);
    ArgumentNullException.ThrowIfNull(logger);
    ArgumentNullException.ThrowIfNull(publisher);

    string errorName = PasskeyCeremonyFailure.NormalizeErrorName(passkeyCeremonyFailure.Name);
    string ceremonyKindName = GetCeremonyKindName(passkeyCeremonyKind);

    Activity? activity = Activity.Current;
    if (activity is not null)
    {
      activity.SetTag(ErrorNameTag, errorName);
      activity.SetTag(CeremonyKindTag, ceremonyKindName);
    }

    logger.LogWarning
    (
      "Passkey {CeremonyKind} ceremony failed in browser with {BrowserErrorName}.",
      ceremonyKindName,
      errorName
    );

    OutcomeNotification? outcomeNotification = ToNotification(passkeyCeremonyKind, passkeyCeremonyFailure);
    if (outcomeNotification is not null)
    {
      await publisher.Publish(outcomeNotification, cancellationToken);
    }
  }
}
