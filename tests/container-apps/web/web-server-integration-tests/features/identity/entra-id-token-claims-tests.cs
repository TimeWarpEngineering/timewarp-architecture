#region Purpose
// Host-free coverage for EntraIdTokenClaims.TryRead first-failing-check reasons.
#endregion

#region Design
// ClaimsPrincipal only — no host. Distinguishes missing vs unparsable tid/oid and missing iss so
// the HTTP adapter can name the check without logging values.
#endregion

namespace EntraIdTokenClaims_;

internal class TryRead_Given_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
  [ExternalId("Microsoft Entra mints the object id (oid claim).")]
  private static readonly Guid ObjectId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
  private const string Issuer = "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000001/v2.0";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryRead_Given_>();

  public static Task Complete_Short_Names_Should_Succeed()
  {
    ClaimsPrincipal claimsPrincipal = PrincipalWith(
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer),
      new Claim("name", "Test User"));

    bool read = EntraIdTokenClaims.TryRead(
      claimsPrincipal,
      out EntraIdTokenClaims entraIdTokenClaims,
      out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure);

    read.ShouldBeTrue();
    entraIdTokenClaimReadFailure.ShouldBe(EntraIdTokenClaimReadFailure.None);
    entraIdTokenClaims.TenantId.ShouldBe(TenantId);
    entraIdTokenClaims.ObjectId.ShouldBe(ObjectId);
    entraIdTokenClaims.Issuer.ShouldBe(Issuer);
    entraIdTokenClaims.DisplayName.ShouldBe("Test User");
    entraIdTokenClaims.PreferredUsername.ShouldBeNull();
    entraIdTokenClaims.AccountHint.ShouldBeNull("name identifies the person, not the account");
    return Task.CompletedTask;
  }

  public static Task Preferred_Username_Should_Be_The_Account_Hint()
  {
    ClaimsPrincipal claimsPrincipal = PrincipalWith(
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer),
      new Claim("name", "Test User"),
      new Claim("preferred_username", "Steven.Cramer@TimeWarp.Enterprises"));

    bool read = EntraIdTokenClaims.TryRead(
      claimsPrincipal,
      out EntraIdTokenClaims entraIdTokenClaims,
      out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure);

    read.ShouldBeTrue();
    entraIdTokenClaimReadFailure.ShouldBe(EntraIdTokenClaimReadFailure.None);
    entraIdTokenClaims.DisplayName.ShouldBe("Test User");
    entraIdTokenClaims.PreferredUsername.ShouldBe("Steven.Cramer@TimeWarp.Enterprises");
    entraIdTokenClaims.AccountHint.ShouldBe("Steven.Cramer@TimeWarp.Enterprises");
    return Task.CompletedTask;
  }

  public static Task Name_Only_Should_Leave_Account_Hint_Null()
  {
    ClaimsPrincipal claimsPrincipal = PrincipalWith(
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer),
      new Claim("name", "Test User"));

    EntraIdTokenClaims.TryRead(claimsPrincipal, out EntraIdTokenClaims entraIdTokenClaims, out _).ShouldBeTrue();
    entraIdTokenClaims.PreferredUsername.ShouldBeNull();
    entraIdTokenClaims.AccountHint.ShouldBeNull("name identifies the person, not the account");
    return Task.CompletedTask;
  }

  public static Task Neither_Name_Nor_Preferred_Username_Should_Leave_Account_Hint_Null()
  {
    ClaimsPrincipal claimsPrincipal = PrincipalWith(
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer));

    EntraIdTokenClaims.TryRead(claimsPrincipal, out EntraIdTokenClaims entraIdTokenClaims, out _).ShouldBeTrue();
    entraIdTokenClaims.DisplayName.ShouldBeNull();
    entraIdTokenClaims.PreferredUsername.ShouldBeNull();
    entraIdTokenClaims.AccountHint.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Schema_Uri_Fallbacks_Should_Succeed()
  {
    ClaimsPrincipal claimsPrincipal = PrincipalWith(
      new Claim("http://schemas.microsoft.com/identity/claims/tenantid", TenantId.ToString("D")),
      new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", ObjectId.ToString("D")),
      new Claim("iss", Issuer));

    bool read = EntraIdTokenClaims.TryRead(
      claimsPrincipal,
      out EntraIdTokenClaims entraIdTokenClaims,
      out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure);

    read.ShouldBeTrue();
    entraIdTokenClaimReadFailure.ShouldBe(EntraIdTokenClaimReadFailure.None);
    entraIdTokenClaims.TenantId.ShouldBe(TenantId);
    entraIdTokenClaims.ObjectId.ShouldBe(ObjectId);
    return Task.CompletedTask;
  }

  public static Task Missing_Tid_Should_Report_MissingTenantId()
  {
    AssertFailure(
      EntraIdTokenClaimReadFailure.MissingTenantId,
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer));
    return Task.CompletedTask;
  }

  public static Task Unparsable_Tid_Should_Report_UnparsableTenantId()
  {
    AssertFailure(
      EntraIdTokenClaimReadFailure.UnparsableTenantId,
      new Claim("tid", "not-a-guid"),
      new Claim("oid", ObjectId.ToString("D")),
      new Claim("iss", Issuer));
    return Task.CompletedTask;
  }

  public static Task Missing_Oid_Should_Report_MissingObjectId()
  {
    AssertFailure(
      EntraIdTokenClaimReadFailure.MissingObjectId,
      new Claim("tid", TenantId.ToString("D")),
      new Claim("iss", Issuer));
    return Task.CompletedTask;
  }

  public static Task Unparsable_Oid_Should_Report_UnparsableObjectId()
  {
    AssertFailure(
      EntraIdTokenClaimReadFailure.UnparsableObjectId,
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", "not-a-guid"),
      new Claim("iss", Issuer));
    return Task.CompletedTask;
  }

  public static Task Missing_Iss_Should_Report_MissingIssuer()
  {
    AssertFailure(
      EntraIdTokenClaimReadFailure.MissingIssuer,
      new Claim("tid", TenantId.ToString("D")),
      new Claim("oid", ObjectId.ToString("D")));
    return Task.CompletedTask;
  }

  public static Task Problem_Detail_Should_Name_The_Failing_Check_Without_Values()
  {
    SharedProblemDetails missingOidSharedProblemDetails = IdentityProblems.InvalidEntraToken(
      EntraIdTokenClaimReadFailure.MissingObjectId);
    missingOidSharedProblemDetails.Title.ShouldBe("Invalid Entra token");
    missingOidSharedProblemDetails.Status.ShouldBe(400);
    missingOidSharedProblemDetails.Detail.ShouldBe("The Entra ID token is missing the oid claim.");
    (missingOidSharedProblemDetails.Detail ?? "").ShouldNotContain(ObjectId.ToString("D"));
    (missingOidSharedProblemDetails.Detail ?? "").ShouldNotContain(TenantId.ToString("D"));
    return Task.CompletedTask;
  }

  private static void AssertFailure(EntraIdTokenClaimReadFailure expectedEntraIdTokenClaimReadFailure, params Claim[] claims)
  {
    bool read = EntraIdTokenClaims.TryRead(
      PrincipalWith(claims),
      out EntraIdTokenClaims parsedEntraIdTokenClaims,
      out EntraIdTokenClaimReadFailure entraIdTokenClaimReadFailure);
    read.ShouldBeFalse();
    entraIdTokenClaimReadFailure.ShouldBe(expectedEntraIdTokenClaimReadFailure);
    parsedEntraIdTokenClaims.ShouldBe(default);
  }

  private static ClaimsPrincipal PrincipalWith(params Claim[] claims) =>
    new(new ClaimsIdentity(claims, authenticationType: "test"));
}
