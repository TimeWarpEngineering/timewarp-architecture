#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Jaribu runfile: app-registration tenant label formatting and the home-tenant GUID test.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{
  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class EntraTenantLabelGiven
  {
    private static readonly Guid TimeWarp = Guid.Parse("a16bcaef-ea01-44ad-be12-249a17658692");

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<EntraTenantLabelGiven>();

    public static Task FormatIncludesGuidWithNameAndDomain()
    {
      EntraTenantLabel.FormatTenantLabel(
        "TimeWarp Enterprises LLC",
        "timewarp.engineering",
        TimeWarp.ToString("D"))
        .ShouldBe($"TimeWarp Enterprises LLC (timewarp.engineering) — {TimeWarp:D}");
      EntraTenantLabel.FormatTenantLabel(
        "TimeWarp Enterprises LLC",
        null,
        TimeWarp.ToString("D"))
        .ShouldBe($"TimeWarp Enterprises LLC — {TimeWarp:D}");
      EntraTenantLabel.FormatTenantLabel(
        null,
        "timewarp.engineering",
        TimeWarp.ToString("D"))
        .ShouldBe($"timewarp.engineering — {TimeWarp:D}");
      EntraTenantLabel.FormatTenantLabel(null, null, TimeWarp.ToString("D"))
        .ShouldBe(TimeWarp.ToString("D"));
      EntraTenantLabel.FormatTenantLabel(null, null, "organizations")
        .ShouldBe("organizations");
      return Task.CompletedTask;
    }

    public static Task TryParseTenantIdAcceptsOnlyNonEmptyGuid()
    {
      EntraTenantLabel.TryParseTenantId($" {TimeWarp:D} ", out Guid parsed).ShouldBeTrue();
      parsed.ShouldBe(TimeWarp);
      EntraTenantLabel.TryParseTenantId("organizations", out _).ShouldBeFalse();
      EntraTenantLabel.TryParseTenantId(Guid.Empty.ToString("D"), out _).ShouldBeFalse();
      EntraTenantLabel.TryParseTenantId(null, out _).ShouldBeFalse();
      return Task.CompletedTask;
    }
  }
}
