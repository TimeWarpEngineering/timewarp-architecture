# RR-identity-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-05 against the review standard, the finding, and the cited code. Reading those sources first.

The claim is that `ReadInt32` throws `OverflowException` past the COSE parser's catch filter. I'll check that call and the registration path that uses it.

The XML documents `OverflowException`, which is not implementation evidence. I'll read `ReadInt32` in the 11.0.1 assembly and the registration contract that calls this parser.

RR-identity-05 Uphold

The throw is real on the path this parser uses. `CoseKey.TryParse` reads every map label, and the key type, the algorithm, and an integer curve, with `CborReader.ReadInt32` (`cose-key.cs:92`, `:96`, `:99`, `:104`). The catch at `:146` keeps only `CborContentException` and `InvalidOperationException`. In `System.Formats.Cbor` 11.0.1, `ReadInt32` is `checked((int)PeekSignedInteger(...))`. `PeekSignedInteger` decodes major types 0 and 1 and uses checked casts to `long`. A value outside `Int32` (and an unsigned value above `Int64.MaxValue`) throws `OverflowException`. `OverflowException` is not one of the two filtered types.

`new CborReader(bytes)` uses `CborConformanceMode.Strict`. That mode does not require a canonical integer width: `RequiresCanonicalIntegerRepresentation` is false for both Lax and Strict, and true only for Canonical and Ctap2Canonical. An out-of-range integer therefore still reaches the checked cast, whether the encoding is minimal or wider than it needs to be. A non-integer label throws `InvalidOperationException` and is already caught. An unknown label whose value is a huge integer is skipped by `SkipValue` and does not hit `ReadInt32`. Neither of those is the trigger the finding names.

The bytes get there. `AttestationObject.TryParse` takes `authData` as an opaque byte string. `AuthenticatorData.TryParse` slices the trailing bytes into `CosePublicKey` without reading them as CBOR. `WebAuthnRegistration.Verify` then calls `CoseKey.TryParse` with no catch (`webauthn-registration.cs:147`). `false` would be `MalformedCoseKey`. `PasskeyRegistrationCeremony.TryCompleteAsync` calls `Verify` with no catch, after it has already consumed the registration challenge. `CompletePasskeyRegistration.Handler` catches only `InvalidOperationException`, and only around the later credential insert. The command is `[EndpointAllowAnonymous]` on `api/identity/passkey/register`. `StartPasskeyRegistration` is anonymous too, so the caller can obtain a challenge, then send client data and authenticator data that satisfy origin, rpId hash, user presence, and credential-id equality, with one COSE integer outside the 32-bit range. Nothing in that request writes a principal or a credential. The challenge burn is the same one that a returned `MalformedCoseKey` would already do.

The same `TryParse` runs for an authenticated add-passkey through that ceremony. Assertion parsing reads the stored COSE key, which this server saves only after `TryParse` has returned true, so a registration that throws does not plant a later assertion failure.

The trigger is constructed. COSE labels, key types, algorithms, and P-256 curve ids that authenticators emit fit in `Int32`. No org walk produces this map. The Design region in `cose-key.cs` still requires every failure in the file to be a `Try*` bool, and `webauthn-registration.cs:44` says adversarial bytes never throw.

Adding `OverflowException` to the filter is the smallest fix: the existing `false` return becomes `MalformedCoseKey`. The RSA note at `:179` is a separate leak. `RSA.Create` is assigned to `asymmetricAlgorithm` only after `ImportParameters`. A `CryptographicException` is caught and the local `RSA` is not disposed. That filter change does not dispose it. The fuzz recurrence named in the finding would catch another escaping exception. It would not catch this undisposed object.

Status: complete
