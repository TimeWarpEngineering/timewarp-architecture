#region Purpose
// Host-supplied browser session facts for the OpenAPI document: the ASP.NET scheme name and the cookie name.
#endregion

#region Design
// foundation-server cannot reference IdentitySessionDefaults (identity-host). The web host
// passes the scheme name endpoints list in AuthSchemes and the cookie name the cookie handler
// sets, the same way it passes OpenApiAgentBearer. IsDefaultScheme says an authorized endpoint
// with no AuthSchemes is authenticated by this scheme, because it is the host's DefaultScheme.
#endregion

namespace TimeWarp.Foundation;

public sealed class OpenApiSessionCookie
{
  public string SchemeName { get; }

  public string CookieName { get; }

  public bool IsDefaultScheme { get; }

  public OpenApiSessionCookie(string schemeName, string cookieName, bool isDefaultScheme)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(schemeName);
    ArgumentException.ThrowIfNullOrWhiteSpace(cookieName);
    SchemeName = schemeName;
    CookieName = cookieName;
    IsDefaultScheme = isDefaultScheme;
  }
}
