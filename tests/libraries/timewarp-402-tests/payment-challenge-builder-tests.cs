#region Purpose
// Challenge encode/decode round-trips and Ready-only Build guard (never 402 from bad config).
#endregion

namespace PaymentChallengeBuilder_;

internal class BuildAndCodec
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BuildAndCodec>();

  private const string ValidPayTo = "0x000000000000000000000000000000000000dEaD";

  public static Task Build_emits_base64_json_with_accepts_and_resource()
  {
    PaymentOptions paymentOptions = PaymentOptions.CreateTestnetDefaults(ValidPayTo, "/api/tip", "$0.01");

    (PaymentRequiredPayload paymentRequiredPayload, string header) = PaymentChallengeBuilder.Build(paymentOptions);

    paymentRequiredPayload.X402Version.ShouldBe(2);
    paymentRequiredPayload.Accepts.Count.ShouldBe(1);
    paymentRequiredPayload.Accepts[0].PayTo.ShouldBe(ValidPayTo);
    paymentRequiredPayload.Accepts[0].Price.ShouldBe("$0.01");
    paymentRequiredPayload.PaymentResource!.Path.ShouldBe("/api/tip");

    string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(header);
    json.ShouldNotBeNull();
    json.ShouldContain("\"accepts\"");
    json.ShouldContain(ValidPayTo);
    return Task.CompletedTask;
  }

  public static Task Build_throws_when_disabled()
  {
    PaymentOptions paymentOptions = PaymentOptions.CreateTestnetDefaults(ValidPayTo, "/api/tip") with
    {
      Enabled = false,
    };

    Should.Throw<InvalidOperationException>(() => PaymentChallengeBuilder.Build(paymentOptions));
    return Task.CompletedTask;
  }

  public static Task Encode_and_decode_round_trip()
  {
    var body = new { success = true, transaction = "0xroundtrip" };
    string header = PaymentChallengeBuilder.EncodeHeaderPayload(body);
    string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(header);
    json.ShouldNotBeNull();
    json.ShouldContain("0xroundtrip");
    return Task.CompletedTask;
  }

  public static Task TryDecode_returns_null_for_garbage()
  {
    PaymentChallengeBuilder.TryDecodeHeaderPayload("not-base64!!").ShouldBeNull();
    PaymentChallengeBuilder.TryDecodeHeaderPayload(null).ShouldBeNull();
    PaymentChallengeBuilder.TryDecodeHeaderPayload("").ShouldBeNull();
    return Task.CompletedTask;
  }
}
