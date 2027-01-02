#region Purpose
// Register scoped tenancy services and gate marked endpoints after authentication.
#endregion

namespace TimeWarp.Architecture;

public static class TenantMiddleware
{
  public static void AddTenancy(this IServiceCollection serviceCollection)
  {
    serviceCollection.AddScoped<TenantContext>();
    serviceCollection.TryAddScoped<ITenantDirectory, EmptyTenantDirectory>();
    serviceCollection.TryAddScoped<ITenantMembership, EmptyTenantDirectory>();
  }

  public static void UseTenantEndpoints(this IApplicationBuilder applicationBuilder) =>
    applicationBuilder.Use(static async (httpContext, nextRequestDelegate) =>
    {
      if (httpContext.GetEndpoint()?.Metadata.GetMetadata<TenantEndpointAttribute>() is not null)
      {
        TenantContext tenantContext = httpContext.RequestServices.GetRequiredService<TenantContext>();
        ITenantMembership tenantMembership = httpContext.RequestServices.GetRequiredService<ITenantMembership>();
        if (!await tenantContext.AuthorizeAsync(httpContext, tenantMembership).ConfigureAwait(false))
        {
          httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
          return;
        }
      }

      await nextRequestDelegate(httpContext).ConfigureAwait(false);
    });
}
