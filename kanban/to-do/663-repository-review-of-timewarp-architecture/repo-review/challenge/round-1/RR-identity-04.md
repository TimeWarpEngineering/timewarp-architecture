# RR-identity-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-04 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding is a constructed `NullReferenceException` on an unnamed curve. I'll read the parser, its Design rule, and the registration path that calls it.

RR-identity-04 Uphold

The throw is at `agent-public-key.cs:107`. After a successful `ImportSubjectPublicKeyInfo` and a full-length `bytesRead` check, `TryImport` does `ecParameters.Curve.Oid.Value` and catches only `CryptographicException`. The Design region at lines 43–45 says `TryParse` never throws on adversarial input.

On .NET 11.0.1 (Linux OpenSSL), an SPKI whose domain parameters are explicit is parsed by `EccKeyFormatHelper.GetSpecifiedECCurveCore` into `ECCurveType.PrimeShortWeierstrass` with the `Oid` backing field left unset. `ECOpenSsl.ExportParameters` then takes `ExportExplicitCurveParametersFromEvpPKey` when `EvpPKeyEcHasExplicitEncoding` is true or `EvpPKeyGetCurveName` is null. `GetEcCurveParameters` sets `CurveType` and the field elements and never sets `Oid`. The `Oid` getter returns that null field, so `.Value` is a `NullReferenceException`. A named P-256 key still has OID `1.2.840.10045.3.1.7` and does not take this path. An explicit encoding that fails ASN.1 or `Validate` throws `CryptographicException` and is already caught. That does not cover a well-formed explicit prime256v1 SPKI, which is under the 2048-byte cap (`MaxSpkiLength`).

`CompleteAgentKeyRegistration` is `[EndpointAllowAnonymous]`. `AgentKeyRegistrationCeremony.TryCompleteAsync` consumes the challenge, then calls `TryParse`, and maps `false` to `IdentityProblems.InvalidPublicKey()` (HTTP 400). The handler catches only `InvalidOperationException` from the later credential insert. Nothing maps `NullReferenceException` to that 400. The assignment `ecdsa = candidateECDsa` is after line 107, so the `finally` in `TryParse` disposes null and the imported `ECDsa` is left to the finalizer. No principal or credential row is written.

The trigger is constructed: no org walk emits `openssl ecparam -name prime256v1 -param_enc explicit`. A signature that verifies is unnecessary. Any base64url signature is enough, because the throw happens before `AgentKeyProof.Verify`. Checking `Curve.IsNamed` (`CurveType == Named`) before reading `Oid`, and treating an unnamed curve as not P-256, matches the Design rule that the curve OID must be P-256 and lets the existing dispose path run.

ORACLE_RESULT: Done

Status: complete
