#region Purpose
// Apply the account merge policy for chat-key before the source account retires.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public sealed class ChatKeyMergeStep(IProtectedSecretStore protectedSecretStore) : IAccountMergeStep
{
  public async Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mergeRequest);
    PrincipalId sourcePrincipalId = mergeRequest.SourcePrincipalId;
    PrincipalId targetPrincipalId = mergeRequest.TargetPrincipalId;
    if (!protectedSecretStore.StorageAvailable)
    {
      return;
    }

    string source = UserChatTargetNames.NameFor(sourcePrincipalId);
    string target = UserChatTargetNames.NameFor(targetPrincipalId);
    ProtectedSecretRecord? sourceProtectedSecretRecord = await protectedSecretStore.FindAsync(source, cancellationToken).ConfigureAwait(false);
    if (sourceProtectedSecretRecord is null)
    {
      return;
    }

    if (await protectedSecretStore.FindAsync(target, cancellationToken).ConfigureAwait(false) is null)
    {
      string? plaintext = await protectedSecretStore.UnprotectAsync(source, UserChatTargetNames.PurposeFor(sourcePrincipalId), cancellationToken).ConfigureAwait(false);
      if (plaintext is not null)
      {
        await protectedSecretStore.SetAsync(target, UserChatTargetNames.PurposeFor(targetPrincipalId), plaintext,
          sourceProtectedSecretRecord.Suffix, sourceProtectedSecretRecord.SetByPrincipalId, sourceProtectedSecretRecord.SetAt, cancellationToken).ConfigureAwait(false);
      }
    }

    await protectedSecretStore.ClearAsync(source, cancellationToken).ConfigureAwait(false);
  }
}
