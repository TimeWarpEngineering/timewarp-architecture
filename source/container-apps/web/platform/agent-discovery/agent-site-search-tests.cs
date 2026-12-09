#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Host-free coverage of public-site search ranking, the search advertisement, and the Poppy manifest.
#endregion

#region Design
// The corpus is a stub. Ranking, page and operation filters, front matter, and the website-only
// manifest do not need the web host. The agent-readiness suite covers the real index and HTTP.
// No NoWarn preamble. The test class is internal, so CA1707 does not see the Jaribu underscores.
// MemoryCorpus uses a block-body constructor (IDE0021). JsonDocument.Parse is var because the
// type is apparent (IDE0007). The other canonical preamble ids do not fire on this file.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.AgentDiscovery
{

  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("AgentDiscovery")]
  internal class AgentSiteSearch_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgentSiteSearch_Given_>();

    public static Task Rank_Should_Prefer_A_Title_Hit_And_Require_Every_Term()
    {
      AgentSiteDocument[] documents =
      [
        new("Passkeys", "/passkeys", "a page about credentials"),
        new("Auth", "/auth.md", "humans use a passkey ceremony"),
        new("Other", "/other", "no matching words here"),
      ];

      IReadOnlyList<AgentSiteSearchHit> hits = AgentSiteSearch.Rank("passkey", documents);
      hits.Count.ShouldBe(2);
      hits[0].Path.ShouldBe("/passkeys");
      hits[1].Path.ShouldBe("/auth.md");

      IReadOnlyList<AgentSiteSearchHit> phrase = AgentSiteSearch.Rank("passkey ceremony", documents);
      phrase.Count.ShouldBe(1);
      phrase[0].Path.ShouldBe("/auth.md");
      phrase[0].Score.ShouldBeGreaterThan(1);

      AgentSiteSearch.Rank("   ", documents).ShouldBeEmpty();
      return Task.CompletedTask;
    }

    public static Task Render_Should_Start_With_The_Heading_And_Normalize_The_Best_Score()
    {
      AgentSiteSearchHit[] hits =
      [
        new("Auth", "/auth.md", "humans use a passkey", 4),
        new("Notes", "/notes", "passkey mentioned", 2),
      ];

      string markdown = AgentSiteSearch.Render("passkey", hits, new Uri("https://example.test/"));
      markdown.ShouldStartWith("# Search results for: \"passkey\"\n");
      markdown.ShouldContain("Score: 1.000");
      markdown.ShouldContain("Score: 0.500");
      markdown.ShouldContain("[/auth.md](/auth.md)");
      markdown.ShouldContain("Canonical: https://example.test/auth.md");
      return Task.CompletedTask;
    }

    public static Task Filters_Should_Drop_Admin_Developer_And_Templated_Pages()
    {
      AgentSiteSearch.IsPublicPage(true, "/").ShouldBeTrue();
      AgentSiteSearch.IsPublicPage(true, "/SiteMap").ShouldBeTrue();
      AgentSiteSearch.IsPublicPage(true, "/admin/users").ShouldBeFalse();
      AgentSiteSearch.IsPublicPage(true, "/Developer/Claims").ShouldBeFalse();
      AgentSiteSearch.IsPublicPage(true, "/Feedback/{id}").ShouldBeFalse();
      AgentSiteSearch.IsPublicPage(false, "/Passkeys").ShouldBeFalse();
      AgentSiteSearch.IsHiddenPath("/_framework/blazor.webassembly.js").ShouldBeTrue();

      AgentSiteSearch.IsPublicOperation("/api/health", []).ShouldBeTrue();
      AgentSiteSearch.IsPublicOperation("/api/items/{id}", ["Authenticated"]).ShouldBeTrue();
      AgentSiteSearch.IsPublicOperation("/api/admin/roles", ["admin.access"]).ShouldBeFalse();
      AgentSiteSearch.IsPublicOperation("/api/identity/me", ["developer.access"]).ShouldBeFalse();
      AgentSiteSearch.IsPublicOperation("/debugger/test", []).ShouldBeFalse();
      AgentSiteSearch.IsPublicOperation("/api/roles", [Features.PermissionIds.AdminRolesRead]).ShouldBeFalse();
      AgentSiteSearch.IsPublicOperation("/api/claims", [Features.PermissionIds.DeveloperClaimsRead]).ShouldBeFalse();
      AgentSiteSearch.IsPublicOperation("/api/feedback", [Features.PermissionIds.FeedbackRead]).ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static async Task Service_Should_Rank_A_Loaded_Corpus_And_Report_An_Unavailable_One()
    {
      AgentSiteSearchService readyAgentSiteSearchService = new(new MemoryCorpus(
      [
        new AgentSiteDocument("Auth", "/auth.md", "passkey sign-in"),
      ]));
      AgentSiteSearchAnswer readyAgentSiteSearchAnswer = await readyAgentSiteSearchService.SearchAsync("passkey");
      readyAgentSiteSearchAnswer.Available.ShouldBeTrue();
      readyAgentSiteSearchAnswer.Hits.Count.ShouldBe(1);
      readyAgentSiteSearchAnswer.Hits[0].Excerpt.ShouldContain("passkey");

      AgentSiteSearchService unavailableAgentSiteSearchService = new(new MemoryCorpus(null));
      AgentSiteSearchAnswer unavailableAgentSiteSearchAnswer = await unavailableAgentSiteSearchService.SearchAsync("passkey");
      unavailableAgentSiteSearchAnswer.Available.ShouldBeFalse();
      unavailableAgentSiteSearchAnswer.Hits.ShouldBeEmpty();
    }

    public static Task Advertisement_Should_Insert_Agent_Front_Matter_Without_Encoding_The_Placeholder()
    {
      Uri originUri = new("https://example.test/");
      string endpoint = AgentSearchAdvertisement.Endpoint(originUri);
      endpoint.ShouldBe("https://example.test/.well-known/search?q={query}");
      endpoint.ShouldNotContain("%7B");

      const string markdown = "---\ntitle: Home\n---\n# Hi\n";
      string updated = AgentSearchAdvertisement.InsertFrontMatter(markdown, originUri);
      updated.ShouldStartWith("---\nagent:\n");
      updated.ShouldContain("endpoint: \"https://example.test/.well-known/search?q={query}\"");
      updated.ShouldContain("method: GET");
      updated.ShouldContain("title: Home");
      updated.ShouldContain("# Hi");
      AgentSearchAdvertisement.InsertFrontMatter(updated, originUri).ShouldBe(updated);

      string wrapped = AgentSearchAdvertisement.InsertFrontMatter("# Bare\n", originUri);
      wrapped.ShouldStartWith("---\nagent:\n");
      wrapped.ShouldContain("# Bare");
      return Task.CompletedTask;
    }

    public static Task Poppy_Should_Be_Website_Only_And_Strip_Www_And_Port()
    {
      PoppyManifest.Domain("www.Example.org").ShouldBe("Example.org");
      PoppyManifest.Domain("www.example.org:443").ShouldBe("example.org");
      PoppyManifest.Domain("[::1]:443").ShouldBe("[::1]:443");

      string json = PoppyManifest.Render("TimeWarp.Architecture", "www.example.org");
      using var jsonDocument = JsonDocument.Parse(json);
      JsonElement root = jsonDocument.RootElement;
      root.GetProperty("protocol_version").GetString().ShouldBe("0.1");
      root.GetProperty("organization").GetProperty("name").GetString().ShouldBe("TimeWarp.Architecture");
      root.GetProperty("organization").GetProperty("domain").GetString().ShouldBe("example.org");
      root.GetProperty("web").ValueKind.ShouldBe(JsonValueKind.Object);
      root.GetProperty("web").GetRawText().ShouldBe("{}");
      return Task.CompletedTask;
    }

    private sealed class MemoryCorpus : IAgentSiteSearchCorpus
    {
      private readonly IReadOnlyList<AgentSiteDocument>? Documents;

      public MemoryCorpus(IReadOnlyList<AgentSiteDocument>? documents)
      {
        Documents = documents;
      }

      public Task<IReadOnlyList<AgentSiteDocument>?> LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Documents);
    }
  }
}
