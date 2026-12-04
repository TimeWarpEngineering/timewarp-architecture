#region Purpose
// Host-free coverage that HttpRequestHostAccessor reads the public host from X-Forwarded-Host
// (first value, port stripped) and falls back to Request.Host when it is absent.
#endregion

namespace HttpRequestHostAccessor_;

internal class GetRequestHost_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRequestHost_Should>();

  public static Task Return_Request_Host_When_X_Forwarded_Host_Is_Absent()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work", 443);

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Return_X_Forwarded_Host_Over_Request_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("web-server", 8080);
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "arch.timewarp.work";

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Strip_Port_From_X_Forwarded_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("web-server");
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "arch.timewarp.work:63610";

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Return_Forged_X_Forwarded_Host_Unchanged_For_Selection_To_Reject()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "evil.test";

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("evil.test");

    return Task.CompletedTask;
  }

  public static Task Return_First_Entry_Of_Comma_Separated_X_Forwarded_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("web-server");
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "arch.timewarp.work:443, evil.test";

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Return_First_Value_Of_Repeated_X_Forwarded_Host()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("web-server");
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = new Microsoft.Extensions.Primitives.StringValues(["arch.timewarp.work", "evil.test"]);

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Return_Request_Host_When_X_Forwarded_Host_Is_Empty()
  {
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "";

    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor { HttpContext = defaultHttpContext });

    httpRequestHostAccessor.GetRequestHost().ShouldBe("arch.timewarp.work");

    return Task.CompletedTask;
  }

  public static Task Return_Null_When_HttpContext_Is_Missing()
  {
    HttpRequestHostAccessor httpRequestHostAccessor = new(new HttpContextAccessor());

    httpRequestHostAccessor.GetRequestHost().ShouldBeNull();

    return Task.CompletedTask;
  }
}
