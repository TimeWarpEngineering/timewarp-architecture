#region Purpose
// In-proc proof that a role-store failure for an authenticated principal is 503, never 401.
#endregion

#region Design
// IClaimsTransformation → EffectiveRolesResolver → IPrincipalRoleStore. A throw on
// GetRoleIdsAsync must not be Challenge 401 (PolicyEvaluator treats failed authenticate as
// Challenge) and must not be empty-roles 403. This class owns its HostGraph (C-create) so it can
// DI-replace IPrincipalRoleStore with a Get-throwing fake — no live Postgres race. Registration
// stays anonymous (no cookie yet, so Transform does not call Get); TryClaimFirstAdministrator
// on the fake is a no-op so CompletePasskeyRegistration can mint a cookie. The next request
// with that cookie hits Transform and must be 503. Anonymous GetRoles on the same host stays
// 401 (store is not consulted). Isolated HttpClients so the shared jar cannot leak the cookie
// into the anonymous case.
#endregion

namespace RoleResolutionFailure_;

[TestTag("Integration")]
internal class Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ReplaceRoleStore);
#else
    HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: ReplaceRoleStore);
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Unauthorized_Given_Anonymous_Get_When_RoleStoreThrows()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task ServiceUnavailable_Given_AuthenticatedPrincipal_When_RoleStoreThrows()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    httpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
  }

  private static void ReplaceRoleStore(IServiceCollection serviceCollection)
  {
    serviceCollection.RemoveAll<IPrincipalRoleStore>();
    serviceCollection.AddSingleton<IPrincipalRoleStore, ThrowingGetPrincipalRoleStore>();
  }

  private sealed class ThrowingGetPrincipalRoleStore : IPrincipalRoleStore
  {
    public Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
      PrincipalId principalId,
      CancellationToken cancellationToken = default) =>
      throw new InvalidOperationException("simulated role-store failure");

    public Task SetRoleIdsAsync(
      PrincipalId principalId,
      IReadOnlyList<RoleId> roleIds,
      CancellationToken cancellationToken = default) =>
      Task.CompletedTask;

    public Task<bool> TrySetRoleIdsAsync(
      PrincipalId principalId,
      IReadOnlyList<RoleId> roleIds,
      Func<Task<bool>> canWrite,
      CancellationToken cancellationToken = default) =>
      Task.FromResult(false);

    public Task<bool> TryClaimFirstAdministratorAsync(
      PrincipalId principalId,
      CancellationToken cancellationToken = default) =>
      Task.FromResult(false);
  }
}
