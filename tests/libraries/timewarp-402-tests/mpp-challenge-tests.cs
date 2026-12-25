#region Purpose
// MPP challenge binding (draft-httpauth-payment-01 HMAC test vectors), header text, and credential round trip and tamper.
#endregion

#region Design
// The three id vectors are the draft's (secret "test-vector-secret"). A credential that echoes a
// challenge with any bound member changed no longer verifies; description is not bound.
#endregion

namespace MppChallengeBinder_;

internal class Binding
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Binding>();

  private static readonly MppChallengeBinder SpecMppChallengeBinder = MppChallengeBinder.FromSecret("test-vector-secret");

  private static MppChallenge SpecChallenge() => new()
  {
    Id = "",
    Realm = "api.example.com",
    Method = "tempo",
    Intent = "charge",
    Request = "eyJhbW91bnQiOiIxMDAwMDAwIn0",
  };

  public static Task Matches_draft_vector_without_optional_slots()
  {
    SpecMppChallengeBinder.ComputeId(SpecChallenge()).ShouldBe("X6v1eo7fJ76gAxqY0xN9Jd__4lUyDDYmriryOM-5FO4");
    return Task.CompletedTask;
  }

  public static Task Matches_draft_vector_with_header()
  {
    SpecMppChallengeBinder.ComputeId(SpecChallenge() with { Header = MppHeaders.PaymentAuthorization })
      .ShouldBe("S91xi-OFGZPMs-j7GsX0FDpIkmCcZT1P9XyV58WNy_U");
    return Task.CompletedTask;
  }

  public static Task Matches_draft_vector_with_header_and_opaque()
  {
    SpecMppChallengeBinder.ComputeId(SpecChallenge() with { Header = MppHeaders.PaymentAuthorization, Opaque = "eyJwaSI6InBpXzEyMyJ9" })
      .ShouldBe("CJ4X1O4aTDmS59hfdhnhBtxIQjWDOf0bcrhsswwMOW8");
    return Task.CompletedTask;
  }

  public static Task Bound_challenge_verifies_and_any_bound_change_does_not()
  {
    MppChallenge mppChallenge = SpecMppChallengeBinder.Bind(SpecChallenge() with { Expires = "2026-12-13T12:05:00Z" });

    SpecMppChallengeBinder.IsBound(mppChallenge).ShouldBeTrue();
    SpecMppChallengeBinder.IsBound(mppChallenge with { Description = "display only" }).ShouldBeTrue();
    SpecMppChallengeBinder.IsBound(mppChallenge with { Request = "eyJhbW91bnQiOiIxIn0" }).ShouldBeFalse();
    SpecMppChallengeBinder.IsBound(mppChallenge with { Expires = "2027-12-13T12:05:00Z" }).ShouldBeFalse();
    SpecMppChallengeBinder.IsBound(mppChallenge with { Realm = "evil.example" }).ShouldBeFalse();
    SpecMppChallengeBinder.IsBound(mppChallenge with { Header = MppHeaders.PaymentAuthorization }).ShouldBeFalse();
    MppChallengeBinder.FromSecret("another-binding-secret").IsBound(mppChallenge).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class HeaderAndCredential
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<HeaderAndCredential>();

  public static Task Header_value_is_payment_scheme_with_quoted_params()
  {
    MppFixture mppFixture = new();
    MppChallenge mppChallenge = mppFixture.Challenge(MppFixture.Options());

    string headerValue = mppChallenge.ToHeaderValue();

    headerValue.ShouldStartWith("Payment id=\"" + mppChallenge.Id + "\", realm=\"api.example.test\", method=\"evm\", intent=\"charge\", request=\"");
    headerValue.ShouldContain("expires=\"2026-12-13T12:05:00Z\"");
    headerValue.ShouldContain("opaque=\"");
    headerValue.ShouldNotContain("header=");
    mppChallenge.Request.ShouldNotContain("=");
    return Task.CompletedTask;
  }

  public static Task Request_is_jcs_evm_charge_for_the_price()
  {
    MppFixture mppFixture = new();
    MppChallenge mppChallenge = mppFixture.Challenge(MppFixture.Options());

    string json = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(mppChallenge.Request));

    json.ShouldBe(
      "{\"amount\":\"100000\",\"currency\":\"" + EvmNetworks.BaseSepoliaUsdc + "\",\"description\":\"Paid resource\","
      + "\"externalId\":\"/api/tip\",\"methodDetails\":{\"chainId\":84532,\"credentialTypes\":[\"authorization\"],\"decimals\":6},"
      + "\"recipient\":\"" + MppFixture.PayTo + "\"}");
    return Task.CompletedTask;
  }

  public static Task Credential_round_trips_challenge_source_and_payload()
  {
    MppFixture mppFixture = new();
    MppChallenge mppChallenge = mppFixture.Challenge(MppFixture.Options(credentialHeader: MppHeaders.PaymentAuthorization));
    string headerValue = MppCredential.Encode(mppChallenge, new JsonObject { ["type"] = "hash", ["hash"] = MppFixture.Hash(1) }, "did:pkh:eip155:84532:" + MppFixture.Payer);

    MppCredential? mppCredential = MppCredential.TryParse(headerValue, out string? reason);

    reason.ShouldBeNull();
    mppCredential.ShouldNotBeNull();
    mppCredential.MppChallenge.ShouldBe(mppChallenge);
    mppCredential.Source.ShouldBe("did:pkh:eip155:84532:" + MppFixture.Payer);
    mppCredential.Payload.GetProperty("hash").GetString().ShouldBe(MppFixture.Hash(1));
    return Task.CompletedTask;
  }

  public static Task Malformed_credentials_are_refused_with_a_reason()
  {
    MppCredential.TryParse("Bearer abc", out string? notPaymentReason).ShouldBeNull();
    notPaymentReason.ShouldBe("not_payment_scheme");
    MppCredential.TryParse("Payment !!!", out string? notBase64Reason).ShouldBeNull();
    notBase64Reason.ShouldBe("credential_not_base64url");
    MppCredential.TryParse("Payment " + Base64Url.EncodeToString("{}"u8), out string? emptyReason).ShouldBeNull();
    emptyReason.ShouldBe("credential_missing_challenge_or_payload");
    MppCredential.TryParse("Payment " + Base64Url.EncodeToString("nope"u8), out string? notJsonReason).ShouldBeNull();
    notJsonReason.ShouldBe("credential_not_json");
    return Task.CompletedTask;
  }
}
