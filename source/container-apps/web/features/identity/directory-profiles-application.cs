#region Purpose
// Let application handlers read directory membership and products define eligibility.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed record DirectoryProfile(PrincipalId PrincipalId, string? DisplayName, string? Email,
  string? JobTitle, string? Department, string? Office, bool Included);

public interface IDirectoryProfiles
{
  Task<DirectoryProfile?> FindAsync(PrincipalId principalId, CancellationToken cancellationToken = default);
}

public sealed record DirectoryPerson(
  [ExternalId("Microsoft Entra object identifier.")] Guid Id, string? DisplayName, string? Mail,
  string? UserPrincipalName, string? JobTitle, string? Department, string? OfficeLocation,
  bool AccountEnabled, string? UserType, int Licences);

public interface IDirectoryInclusion
{
  string? SkipReason(DirectoryPerson directoryPerson);
}

public sealed class DirectoryBusyException : Exception;
