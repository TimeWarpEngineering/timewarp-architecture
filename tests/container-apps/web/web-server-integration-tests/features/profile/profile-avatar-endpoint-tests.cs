#region Purpose
// HTTP coverage for put, get, and delete of the signed-in user's profile avatar.
#endregion

#region Design
// Not a Jaribu runfile. The suite host is the in-memory web host, so the avatar store is the
// singleton in-memory store. A passkey cookie is the member session. CI runs this file with
// the server integration suite. Contract types are aliased so they do not collide with the
// application GetProfile type already imported for the host.
// The 403 case gives the principal only the Operator role and narrows that role to settings.read
// through IRoleStore, then restores both, the way the principals authorization tests do. The
// large-body case sends several times MaxBytes, past the endpoint's MaxRequestBodySize, so the
// host refuses the body and HandleAsync writes the 413 as problem+json.
#endregion

namespace ProfileAvatarEndpoint_;

using GetProfile = TimeWarp.Architecture.Features.Profiles.GetProfile;
using UploadProfileAvatar = TimeWarp.Architecture.Features.Profiles.UploadProfileAvatar;
using DeleteProfileAvatar = TimeWarp.Architecture.Features.Profiles.DeleteProfileAvatar;
using ProfileAvatarRules = TimeWarp.Architecture.Features.Profiles.ProfileAvatarRules;
using ProfileAvatarUrls = TimeWarp.Architecture.Features.Profiles.ProfileAvatarUrls;
using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal class ProfileAvatar_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProfileAvatar_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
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

  public static async Task Anonymous_requests_are_not_success()
  {
    using HttpClient httpClient = Client();
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, new ByteArrayContent(Png(128)));
    HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync(ProfileAvatarUrls.Route);
    HttpResponseMessage deleteHttpResponseMessage = await httpClient.DeleteAsync(ProfileAvatarUrls.Route);
    putHttpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    getHttpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    deleteHttpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    ((int)putHttpResponseMessage.StatusCode).ShouldBe(401);
    ((int)getHttpResponseMessage.StatusCode).ShouldBe(401);
    ((int)deleteHttpResponseMessage.StatusCode).ShouldBe(401);
  }

  public static async Task Signed_in_without_profile_permissions_is_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<RoleId> originalRoleIds = await principalRoleStore.GetRoleIdsAsync(principalId);
    IReadOnlyList<string> originalOperatorPermissions =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId);
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.OperatorRoleId]);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId, [PermissionIds.SettingsRead]);

      using HttpClient httpClient = Client();
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
      using ByteArrayContent pngByteArrayContent = new(Png(128));
      pngByteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
      HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, pngByteArrayContent);
      HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync(ProfileAvatarUrls.Route);
      HttpResponseMessage deleteHttpResponseMessage = await httpClient.DeleteAsync(ProfileAvatarUrls.Route);
      putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      deleteHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId, originalOperatorPermissions);
      await principalRoleStore.SetRoleIdsAsync(principalId, [.. originalRoleIds]);
    }
  }

  public static async Task Body_far_over_the_cap_is_413_problem()
  {
    using HttpClient httpClient = await MemberClientAsync();
    using ByteArrayContent hugeByteArrayContent = new(new byte[ProfileAvatarRules.MaxBytes * 4]);
    hugeByteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    HttpResponseMessage tooLargeHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, hugeByteArrayContent);
    ((int)tooLargeHttpResponseMessage.StatusCode).ShouldBe(413);
    tooLargeHttpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    string body = await tooLargeHttpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("at least");
    body.ShouldContain(ProfileAvatarRules.SizeLimitPhrase);
  }

  public static async Task Gif_is_400_and_one_byte_over_is_413()
  {
    using HttpClient httpClient = await MemberClientAsync();
    using ByteArrayContent gifByteArrayContent = new(Encoding.ASCII.GetBytes("GIF89a-not-a-png"));
    gifByteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("image/gif");
    HttpResponseMessage rejectedHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, gifByteArrayContent);
    ((int)rejectedHttpResponseMessage.StatusCode).ShouldBe(400);
    (await rejectedHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("GIF");

    using ByteArrayContent overByteArrayContent = new(new byte[ProfileAvatarRules.MaxBytes + 1]);
    overByteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    HttpResponseMessage tooLargeHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, overByteArrayContent);
    ((int)tooLargeHttpResponseMessage.StatusCode).ShouldBe(413);
    (await tooLargeHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("bytes");
  }

  public static async Task Upload_get_and_delete_update_the_profile_avatar()
  {
    using HttpClient httpClient = await MemberClientAsync();
    byte[] png = Png(128);
    using ByteArrayContent bodyByteArrayContent = new(png);
    bodyByteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    HttpResponseMessage uploadedHttpResponseMessage = await httpClient.PutAsync(ProfileAvatarUrls.Route, bodyByteArrayContent);
    ((int)uploadedHttpResponseMessage.StatusCode).ShouldBe(200);
    UploadProfileAvatar.Response uploadResponse = await ReadAsync<UploadProfileAvatar.Response>(uploadedHttpResponseMessage);
    uploadResponse.HasCustomAvatar.ShouldBeTrue();
    uploadResponse.Avatar.ShouldStartWith("/api/users/current/profile/avatar?v=");
    string hash = uploadResponse.Avatar.Split('=').Last();

    HttpResponseMessage mismatchedHttpResponseMessage = await httpClient.GetAsync(uploadResponse.Avatar + "nope");
    Header(mismatchedHttpResponseMessage, "Cache-Control").ShouldContain("no-cache");
    Header(mismatchedHttpResponseMessage, "X-Content-Type-Options").ShouldBe("nosniff");
    mismatchedHttpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe(ProfileAvatarRules.Png);

    HttpResponseMessage matchedHttpResponseMessage = await httpClient.GetAsync(uploadResponse.Avatar);
    ((int)matchedHttpResponseMessage.StatusCode).ShouldBe(200);
    Header(matchedHttpResponseMessage, "Cache-Control").ShouldContain("immutable");
    Header(matchedHttpResponseMessage, "Cache-Control").ShouldContain("max-age=31536000");
    Header(matchedHttpResponseMessage, "X-Content-Type-Options").ShouldBe("nosniff");
    (await matchedHttpResponseMessage.Content.ReadAsByteArrayAsync()).SequenceEqual(png).ShouldBeTrue();

    HttpResponseMessage bareHttpResponseMessage = await httpClient.GetAsync(ProfileAvatarUrls.Route);
    Header(bareHttpResponseMessage, "Cache-Control").ShouldContain("no-cache");

    GetProfile.Response profileResponse = await ReadAsync<GetProfile.Response>(await httpClient.GetAsync(GetProfile.Query.RouteTemplate));
    profileResponse.HasCustomAvatar.ShouldBeTrue();
    profileResponse.Avatar.ShouldBe(uploadResponse.Avatar);
    profileResponse.Avatar.ShouldContain(hash);

    HttpResponseMessage deletedHttpResponseMessage = await httpClient.DeleteAsync(ProfileAvatarUrls.Route);
    ((int)deletedHttpResponseMessage.StatusCode).ShouldBe(200);
    DeleteProfileAvatar.Response removalResponse = await ReadAsync<DeleteProfileAvatar.Response>(deletedHttpResponseMessage);
    removalResponse.HasCustomAvatar.ShouldBeFalse();
    removalResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");

    ((int)(await httpClient.GetAsync(ProfileAvatarUrls.Route)).StatusCode).ShouldBe(404);
    GetProfile.Response afterResponse = await ReadAsync<GetProfile.Response>(await httpClient.GetAsync(GetProfile.Query.RouteTemplate));
    afterResponse.HasCustomAvatar.ShouldBeFalse();
    afterResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
  }

  private static byte[] Png(int edge)
  {
    byte[] png = new byte[24];
    png[0] = 0x89;
    png[1] = 0x50;
    png[2] = 0x4E;
    png[3] = 0x47;
    png[4] = 0x0D;
    png[5] = 0x0A;
    png[6] = 0x1A;
    png[7] = 0x0A;
    BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(8), 13);
    png[12] = (byte)'I';
    png[13] = (byte)'H';
    png[14] = (byte)'D';
    png[15] = (byte)'R';
    BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(16), (uint)edge);
    BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(20), (uint)edge);
    return png;
  }

  private static HttpClient Client() =>
    new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

  private static async Task<HttpClient> MemberClientAsync()
  {
    (_, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    HttpClient httpClient = Client();
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    return httpClient;
  }

  private static string Header(HttpResponseMessage httpResponseMessage, string name) =>
    string.Join(",", httpResponseMessage.Headers.TryGetValues(name, out IEnumerable<string>? values)
      ? values
      : httpResponseMessage.Content.Headers.GetValues(name));

  private static async Task<T> ReadAsync<T>(HttpResponseMessage httpResponseMessage)
  {
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    return JsonSerializer.Deserialize<T>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException($"Could not read {typeof(T).Name}.");
  }
}
