#region Purpose
// IAccessTokenProvider stand-in so the SPA and its tests run without an identity provider.
#endregion

#region Design
// Registered only via MockAuthenticationRegistration (Development/Testing + Authentication:UseMock).
// The token value is an unvalidated placeholder: it satisfies BaseApiService's bearer-header code
// path but only works against servers that do not verify tokens (mocked or auth-disabled setups).
#endregion

namespace TimeWarp.Architecture.Services;

public partial class MockAccessTokenProvider : IAccessTokenProvider
{
  public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options)
  {
    return GenerateAccessToken();
  }

  public ValueTask<AccessTokenResult> RequestAccessToken()
  {
    return GenerateAccessToken();
  }

  private static ValueTask<AccessTokenResult> GenerateAccessToken()
  {
    AccessToken accessToken = new()
    {
      Value = "dummy-token",
      Expires = DateTimeOffset.Now.AddHours(1)
    };

    return new ValueTask<AccessTokenResult>(Task.FromResult(new AccessTokenResult(AccessTokenResultStatus.Success, accessToken, null, null)));
  }
}
