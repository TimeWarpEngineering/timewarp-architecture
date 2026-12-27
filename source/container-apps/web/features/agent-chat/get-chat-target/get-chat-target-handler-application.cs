#region Purpose
// Returns the site chat target status for an admin. Does not unprotect the key.
#endregion

#region Design
// The endpoint policy already requires settings.write. A missing principal is still 401. The
// setup hint attached here is the host text only: it does not tell the admin to open this page.
// A store failure is the 503 from ISiteChatTarget. The plaintext is not copied onto the response.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetChatTarget;

public sealed class GetChatTarget
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly ISiteChatTarget KeysSiteChatTarget;
    private readonly IHostEnvironment HostEnvironment;
    private readonly IPrincipalStore PrincipalStore;
    private readonly IProfileDirectory ProfileDirectory;
    private readonly CallerPermissionCheck CallerPermissionCheck;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      ISiteChatTarget siteChatTarget,
      IHostEnvironment hostEnvironment,
      IPrincipalStore principalStore,
      IProfileDirectory profileDirectory,
      CallerPermissionCheck callerPermissionCheck)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysSiteChatTarget = siteChatTarget;
      HostEnvironment = hostEnvironment;
      PrincipalStore = principalStore;
      ProfileDirectory = profileDirectory;
      CallerPermissionCheck = callerPermissionCheck;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      if (await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false) is null)
      {
        return ChatTargetProblems.Unauthenticated();
      }

      OneOf<SiteChatTargetStatus, SharedProblemDetails> status =
        await KeysSiteChatTarget.GetStatusAsync(cancellationToken).ConfigureAwait(false);
      if (status.IsT1) return status.AsT1;

      SurvivingAccount? setterSurvivingAccount = null;
      if (status.AsT0.SetByPrincipalId is { } setterPrincipalId)
      {
        bool canReadProfiles = await CallerPermissionCheck
          .HasAsync(PermissionIds.AdminProfilesRead, cancellationToken).ConfigureAwait(false);
        AdminAccountLookup adminAccountLookup = await AdminAccountLookup.LoadAsync(
          PrincipalStore, ProfileDirectory, canReadProfiles, [setterPrincipalId], [], cancellationToken).ConfigureAwait(false);
        setterSurvivingAccount = adminAccountLookup.FindSurvivor(setterPrincipalId);
      }

      return ToResponse(status.AsT0, HostEnvironment.IsDevelopment(), setterSurvivingAccount);
    }
  }

  internal static Response ToResponse(SiteChatTargetStatus siteChatTargetStatus, bool development, SurvivingAccount? setterSurvivingAccount = null) =>
    new(
      managedByHost: siteChatTargetStatus.ManagedByHost,
      configured: siteChatTargetStatus.Configured,
      storageAvailable: siteChatTargetStatus.StorageAvailable,
      canChange: siteChatTargetStatus.CanChange,
      needsReplacement: siteChatTargetStatus.NeedsReplacement,
      suffix: siteChatTargetStatus.Suffix,
      endpoint: siteChatTargetStatus.Endpoint,
      model: siteChatTargetStatus.Model,
      setAt: siteChatTargetStatus.SetAt,
      setByPrincipalId: siteChatTargetStatus.SetByPrincipalId,
      setupHint: AiChatDefaults.HostSetupText(development),
      setterSurvivingAccount: setterSurvivingAccount);
}
