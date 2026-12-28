#region Purpose
// Exercise the public DNS gate without a resolver, subscription or live app.
#endregion

namespace AcaDns_;

internal class Records_Given_
{
  private static readonly AcaDns ExpectedAcaDns = new("app.example.com", "ingress.env.azurecontainerapps.io", "token");
  private const string Missing = """{"Status":3}""";
  private const string Direct = """{"Status":0,"Answer":[{"name":"app.example.com.","type":5,"data":"Ingress.env.azurecontainerapps.io."}]}""";
  private const string Verified = """{"Status":0,"Answer":[{"name":"asuid.app.example.com.","type":16,"data":"\"token\""}]}""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Records_Given_>();

  public static Task Missing_Should_ShowBothExactRecords()
  {
    ExpectedAcaDns.Problems(Missing, Missing).Length.ShouldBe(2);
    ExpectedAcaDns.Instructions.ShouldContain("CNAME app.example.com → ingress.env.azurecontainerapps.io");
    ExpectedAcaDns.Instructions.ShouldContain("TXT asuid.app.example.com → token");
    return Task.CompletedTask;
  }

  public static Task Wrong_Should_RejectIndirectAliasAndWrongVerification()
  {
    const string chain = """{"Status":0,"Answer":[{"name":"app.example.com.","type":5,"data":"alias.example.com."},{"name":"alias.example.com.","type":5,"data":"ingress.env.azurecontainerapps.io."}]}""";
    ExpectedAcaDns.Problems(chain, Verified.Replace("token", "other", StringComparison.Ordinal)).Length.ShouldBe(2);
    return Task.CompletedTask;
  }

  public static Task Proxied_Should_RejectAddressInsteadOfCname()
  {
    ExpectedAcaDns.Problems("""{"Status":0,"Answer":[{"name":"app.example.com.","type":1,"data":"192.0.2.1"}]}""", Verified)
      .Single().ShouldContain("proxied");
    return Task.CompletedTask;
  }

  public static Task DirectAndVerified_Should_Pass()
  {
    ExpectedAcaDns.Problems(Direct, Verified).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task InvalidHost_Should_RefuseBeforeLookup()
  {
    foreach (string value in new[] { "example.com", "https://app.example.com", "app.example.com:443", "a_b.example.com", "127.0.0.1", "*.example.com" })
    {
      Should.Throw<ArgumentException>(() => TimeWarp.Architecture.Aspire.AcaHost.Parse(value));
    }

    TimeWarp.Architecture.Aspire.AcaHost.Parse("APP.example.com").ShouldBe("app.example.com");
    TimeWarp.Architecture.Aspire.AcaHost.Parse("").ShouldBeNull();
    return Task.CompletedTask;
  }
}
