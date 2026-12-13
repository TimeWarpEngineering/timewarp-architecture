#region Purpose
// Bolt11Invoice reads the BOLT #11 spec vectors: network, amount in msat, payment hash, timestamp, and expiry; a bad checksum or mixed case is refused.
#endregion

#region Design
// Strings are the spec's own examples (lightning/bolts 11-payment-encoding.md), so a pass means
// the reader agrees with every other BOLT11 implementation. The coffee invoice is 2500u (250000
// sat) with a one-minute expiry; the donation invoice has no amount; the pico-BTC invoice is the
// exact-msat case; lntb is testnet, which the lightning-charge draft does not list.
#endregion

namespace Bolt11Invoice_;

internal class TryParse
{
  private const string PaymentHash = "0001020304050607080900010203040506070809000102030405060708090102";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryParse>();

  public static Task Coffee_vector_reads_amount_hash_timestamp_and_expiry()
  {
    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse("lnbc2500u1pvjluezsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygspp5qqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqypqdq5xysxxatsyp3k7enxv4jsxqzpu9qrsgquk0rl77nj30yxdy8j9vdx85fkpmdla2087ne0xh8nhedh8w27kyke0lp53ut353s06fv3qfegext0eh0ymjpf39tuven09sam30g4vgpfna3rh").ShouldNotBeNull();

    bolt11Invoice.Network.ShouldBe("mainnet");
    bolt11Invoice.AmountMsats.ShouldBe(250_000_000);
    bolt11Invoice.PaymentHash.ShouldBe(PaymentHash);
    bolt11Invoice.Timestamp.ToUnixTimeSeconds().ShouldBe(1496314658);
    bolt11Invoice.Expiry.ShouldBe(TimeSpan.FromSeconds(60));
    bolt11Invoice.ExpiresAt.ToUnixTimeSeconds().ShouldBe(1496314718);

    return Task.CompletedTask;
  }

  public static Task Donation_vector_has_no_amount_and_default_expiry()
  {
    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse("lnbc1pvjluezsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygspp5qqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqypqdpl2pkx2ctnv5sxxmmwwd5kgetjypeh2ursdae8g6twvus8g6rfwvs8qun0dfjkxaq9qrsgq357wnc5r2ueh7ck6q93dj32dlqnls087fxdwk8qakdyafkq3yap9us6v52vjjsrvywa6rt52cm9r9zqt8r2t7mlcwspyetp5h2tztugp9lfyql").ShouldNotBeNull();

    bolt11Invoice.AmountMsats.ShouldBeNull();
    bolt11Invoice.PaymentHash.ShouldBe(PaymentHash);
    bolt11Invoice.Expiry.ShouldBe(TimeSpan.FromSeconds(3600));

    return Task.CompletedTask;
  }

  public static Task Pico_amount_and_testnet_prefix_read()
  {
    Bolt11Invoice.TryParse("lnbc9678785340p1pwmna7lpp5gc3xfm08u9qy06djf8dfflhugl6p7lgza6dsjxq454gxhj9t7a0sd8dgfkx7cmtwd68yetpd5s9xar0wfjn5gpc8qhrsdfq24f5ggrxdaezqsnvda3kkum5wfjkzmfqf3jkgem9wgsyuctwdus9xgrcyqcjcgpzgfskx6eqf9hzqnteypzxz7fzypfhg6trddjhygrcyqezcgpzfysywmm5ypxxjemgw3hxjmn8yptk7untd9hxwg3q2d6xjcmtv4ezq7pqxgsxzmnyyqcjqmt0wfjjq6t5v4khxsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygsxqyjw5qcqp2rzjq0gxwkzc8w6323m55m4jyxcjwmy7stt9hwkwe2qxmy8zpsgg7jcuwz87fcqqeuqqqyqqqqlgqqqqn3qq9q9qrsgqrvgkpnmps664wgkp43l22qsgdw4ve24aca4nymnxddlnp8vh9v2sdxlu5ywdxefsfvm0fq3sesf08uf6q9a2ke0hc9j6z6wlxg5z5kqpu2v9wz")!.AmountMsats.ShouldBe(967_878_534);
    Bolt11Invoice testnetBolt11Invoice = Bolt11Invoice.TryParse("lntb20m1pvjluezsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygshp58yjmdan79s6qqdhdzgynm4zwqd5d7xmw5fk98klysy043l2ahrqspp5qqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqypqfpp3x9et2e20v6pu37c5d9vax37wxq72un989qrsgqdj545axuxtnfemtpwkc45hx9d2ft7x04mt8q7y6t0k2dge9e7h8kpy9p34ytyslj3yu569aalz2xdk8xkd7ltxqld94u8h2esmsmacgpghe9k8").ShouldNotBeNull();
    testnetBolt11Invoice.Network.ShouldBe("testnet");
    testnetBolt11Invoice.AmountMsats.ShouldBe(2_000_000_000);

    return Task.CompletedTask;
  }

  public static Task Uppercase_reads_and_bad_input_is_refused()
  {
    Bolt11Invoice.TryParse("LNBC2500U1PVJLUEZSP5ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYG3ZYGSPP5QQQSYQCYQ5RQWZQFQQQSYQCYQ5RQWZQFQQQSYQCYQ5RQWZQFQYPQDQ5XYSXXATSYP3K7ENXV4JSXQZPU9QRSGQUK0RL77NJ30YXDY8J9VDX85FKPMDLA2087NE0XH8NHEDH8W27KYKE0LP53UT353S06FV3QFEGEXT0EH0YMJPF39TUVEN09SAM30G4VGPFNA3RH")!.PaymentHash.ShouldBe(PaymentHash);
    Bolt11Invoice.TryParse("lnbc2500u1pvjluezsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygspp5qqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqypqdq5xysxxatsyp3k7enxv4jsxqzpu9qrsgquk0rl77nj30yxdy8j9vdx85fkpmdla2087ne0xh8nhedh8w27kyke0lp53ut353s06fv3qfegext0eh0ymjpf39tuven09sam30g4vgpfna3rq").ShouldBeNull();
    Bolt11Invoice.TryParse("LNBC2500U1pvjluezsp5zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zyg3zygspp5qqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqqqsyqcyq5rqwzqfqypqdq5xysxxatsyp3k7enxv4jsxqzpu9qrsgquk0rl77nj30yxdy8j9vdx85fkpmdla2087ne0xh8nhedh8w27kyke0lp53ut353s06fv3qfegext0eh0ymjpf39tuven09sam30g4vgpfna3rh").ShouldBeNull();
    Bolt11Invoice.TryParse("lnbc1qqqq").ShouldBeNull();
    Bolt11Invoice.TryParse(null).ShouldBeNull();

    return Task.CompletedTask;
  }

  public static Task Test_encoder_round_trips_through_the_reader()
  {
    byte[] paymentHash = SHA256.HashData(new byte[32]);
    DateTimeOffset timestamp = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    string invoice = Bolt11TestEncoder.Encode("bcrt", 21_000, paymentHash, timestamp, TimeSpan.FromSeconds(360));
    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(invoice).ShouldNotBeNull();

    bolt11Invoice.Network.ShouldBe("regtest");
    bolt11Invoice.AmountMsats.ShouldBe(21_000);
    bolt11Invoice.PaymentHash.ShouldBe(Convert.ToHexStringLower(paymentHash));
    bolt11Invoice.ExpiresAt.ShouldBe(timestamp.AddSeconds(360));

    return Task.CompletedTask;
  }
}
