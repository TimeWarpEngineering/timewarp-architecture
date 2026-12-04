#region Purpose
// Round-trip tests for the identity feature contract GetCredentials_Query: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class GetCredentials_Query_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetCredentials_Query_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_RouteProperty()
  {
    GetCredentials.Query query = new() { IncludeRevoked = true };

    GetCredentials.Query parsedQuery = ContractSerialization.RoundTrip(query);

    parsedQuery.IncludeRevoked.ShouldBeTrue();
    return Task.CompletedTask;
  }
}
