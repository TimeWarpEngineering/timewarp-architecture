#region Purpose
// Resolve the public document host and slug before routing the shell and brand assets.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class TenantDocuments
{
  public static void UseTenantDocuments(this IApplicationBuilder applicationBuilder) =>
    applicationBuilder.Use(static async (httpContext, nextRequestDelegate) =>
    {
      HttpRequest httpRequest = httpContext.Request;
      if (httpRequest.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) || httpRequest.Path.StartsWithSegments("/grpc", StringComparison.OrdinalIgnoreCase))
      {
        await nextRequestDelegate(httpContext).ConfigureAwait(false);
        return;
      }

      ITenantDirectory tenantDirectory = httpContext.RequestServices.GetRequiredService<ITenantDirectory>();
      string? host = HttpRequestHostAccessor.GetPublicHost(httpRequest);
      OrganizationId? hostOrganizationId = host is not null
        ? await tenantDirectory.FindVerifiedHostAsync(host, httpContext.RequestAborted).ConfigureAwait(false)
        : null;
      OrganizationId? documentOrganizationId = hostOrganizationId;
      if (httpRequest.Path.StartsWithSegments("/o", StringComparison.OrdinalIgnoreCase, out PathString remainderPathString))
      {
        string slug = (remainderPathString.Value ?? "").Split('/').ElementAtOrDefault(1) ?? "";
        if (string.IsNullOrWhiteSpace(slug) || slug is "." or ".." || slug.Contains('\\', StringComparison.Ordinal))
        {
          httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
          return;
        }

        documentOrganizationId = await tenantDirectory.FindSlugAsync(slug, httpContext.RequestAborted).ConfigureAwait(false);
        if (!documentOrganizationId.HasValue || (hostOrganizationId.HasValue && hostOrganizationId != documentOrganizationId))
        {
          httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
          return;
        }

        int prefixLength = slug.Length + 3;
        string path = httpRequest.Path.Value!;
        httpRequest.PathBase += new PathString(path[..prefixLength]);
        httpRequest.Path = path.Length == prefixLength ? "/" : path[prefixLength..];
      }

      if (documentOrganizationId?.IsEmpty == true)
      {
        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
      }

      httpContext.Items["DocumentOrganizationId"] = documentOrganizationId?.ToString();
      await nextRequestDelegate(httpContext).ConfigureAwait(false);
    });
}
