#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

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

  using System;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class EntraTenantLabel_Given_
  {
    private static readonly Guid TimeWarp = Guid.Parse("a16bcaef-ea01-44ad-be12-249a17658692");

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<EntraTenantLabel_Given_>();

    public static Task Format_Should_Include_Guid_With_Name_And_Domain()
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

    public static Task TryParseTenantId_Should_Accept_Only_A_NonEmpty_Guid()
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
