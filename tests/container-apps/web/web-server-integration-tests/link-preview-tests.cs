#region Purpose
// Host-free coverage that LinkPreview prefers SiteMetadata.BaseUrl, then the forwarded public
// origin, then the request, that the page path drops the query, that an unresolvable origin
// yields no tags instead of throwing, and that the image, site name, title, and image alt come
// from BrandOptions unless SiteMetadata names them.
#endregion

namespace LinkPreview_;

internal class Resolve_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Resolve_Should>();

  public static Task Prefer_Configured_Base_Url_And_Keep_The_Request_Path()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "http";
    defaultHttpContext.Request.Host = new HostString("web-server", 8080);
    defaultHttpContext.Request.Path = "/Login";
    defaultHttpContext.Request.QueryString = new QueryString("?utm=1");
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "https";
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "evil.test";

    LinkPreviewValues linkPreviewValues = Resolved(
      Metadata(baseUrl: "https://arch.timewarp.work/app"),
      defaultHttpContext.Request);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/app/Login");
    linkPreviewValues.ImageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/app/images/og-image.png");
    linkPreviewValues.PageUrlUri.Query.ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Use_Configured_Base_Url_When_There_Is_No_Request()
  {
    LinkPreviewValues linkPreviewValues = Resolved(Metadata(baseUrl: "https://arch.timewarp.work"), httpRequest: null);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/");
    linkPreviewValues.ImageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/images/og-image.png");
    return Task.CompletedTask;
  }

  public static Task Prefer_Forwarded_Origin_Over_The_Internal_Hop()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "http";
    defaultHttpContext.Request.Host = new HostString("web-server", 8080);
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "https";
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "arch.timewarp.work";

    LinkPreviewValues linkPreviewValues = Resolved(Metadata(), defaultHttpContext.Request);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/");
    linkPreviewValues.ImageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/images/og-image.png");
    return Task.CompletedTask;
  }

  public static Task Keep_The_Port_On_The_First_Forwarded_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "http";
    defaultHttpContext.Request.Host = new HostString("web-server");
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "https";
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "localhost:63610, evil.test";

    LinkPreviewValues linkPreviewValues = Resolved(Metadata(), defaultHttpContext.Request);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://localhost:63610/");
    return Task.CompletedTask;
  }

  public static Task Ignore_An_Unknown_Forwarded_Proto()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "javascript";

    LinkPreviewValues linkPreviewValues = Resolved(Metadata(), defaultHttpContext.Request);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://arch.timewarp.work/");
    return Task.CompletedTask;
  }

  public static Task Include_Path_Base_And_Drop_The_Query()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("localhost", 7000);
    defaultHttpContext.Request.PathBase = "/app";
    defaultHttpContext.Request.Path = "/Login";
    defaultHttpContext.Request.QueryString = new QueryString("?utm=discord");

    LinkPreviewValues linkPreviewValues = Resolved(Metadata(), defaultHttpContext.Request);

    linkPreviewValues.PageUrlUri.AbsoluteUri.ShouldBe("https://localhost:7000/app/Login");
    linkPreviewValues.ImageUrlUri.AbsoluteUri.ShouldBe("https://localhost:7000/app/images/og-image.png");
    return Task.CompletedTask;
  }

  public static Task Keep_An_Absolute_Image_Url()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("localhost", 7000);
    BrandOptions brandOptions = new() { OgImageSrc = "https://cdn.example/logos/card.png" };

    LinkPreviewValues linkPreviewValues = Resolved(Metadata(), defaultHttpContext.Request, brandOptions);

    linkPreviewValues.ImageUrlUri.AbsoluteUri.ShouldBe("https://cdn.example/logos/card.png");
    linkPreviewValues.Description.ShouldBe(SiteMetadata.DefaultDescription);
    return Task.CompletedTask;
  }

  public static Task Take_The_Names_From_The_Brand_Unless_Configured()
  {
    BrandOptions brandOptions = new() { ProductName = "Northwind", LogoAlt = "Northwind mark" };
    LinkPreviewValues linkPreviewValues = Resolved(Metadata(baseUrl: "https://northwind.example"), httpRequest: null, brandOptions);
    linkPreviewValues.SiteName.ShouldBe("Northwind");
    linkPreviewValues.Title.ShouldBe("Northwind");
    linkPreviewValues.ImageAlt.ShouldBe("Northwind mark");

    SiteMetadata namedSiteMetadata = Metadata(baseUrl: "https://northwind.example");
    namedSiteMetadata.SiteName = "Northwind Site";
    namedSiteMetadata.Title = "Northwind Home";
    namedSiteMetadata.ImageAlt = "Card";
    LinkPreviewValues configuredLinkPreviewValues = Resolved(namedSiteMetadata, httpRequest: null, brandOptions);
    configuredLinkPreviewValues.SiteName.ShouldBe("Northwind Site");
    configuredLinkPreviewValues.Title.ShouldBe("Northwind Home");
    configuredLinkPreviewValues.ImageAlt.ShouldBe("Card");
    return Task.CompletedTask;
  }

  public static Task Return_Null_When_No_Origin_Can_Be_Resolved()
  {
    LinkPreview.Resolve(Metadata(), new BrandOptions(), httpRequest: null).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Return_Null_For_A_Malformed_Forwarded_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("localhost", 7000);
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "a b";

    LinkPreview.Resolve(Metadata(), new BrandOptions(), defaultHttpContext.Request).ShouldBeNull();
    return Task.CompletedTask;
  }

  private static LinkPreviewValues Resolved(SiteMetadata siteMetadata, HttpRequest? httpRequest, BrandOptions? brandOptions = null)
  {
    LinkPreviewValues? linkPreviewValues = LinkPreview.Resolve(siteMetadata, brandOptions ?? new BrandOptions(), httpRequest);
    linkPreviewValues.ShouldNotBeNull();
    return linkPreviewValues;
  }

  private static SiteMetadata Metadata(string? baseUrl = null) =>
    new()
    {
      BaseUrlUri = baseUrl is null ? null : new Uri(baseUrl),
    };
}
