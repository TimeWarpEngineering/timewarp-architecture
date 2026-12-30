#region Purpose
// Allow or refuse-with-problem result of IEntraSignInPolicy.EvaluateAsync.
#endregion

#region Design
// Not OneOf: products replacing the policy should not take a mediator dependency for this seam.
// Allowed=true implies Problem is null; Refuse requires a problem (Sign-in disabled, Bootstrap
// not allowed, Untrusted tenant). Callers branch on Allowed then write Problem.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class EntraSignInDecision
{
  private EntraSignInDecision(bool allowed, SharedProblemDetails? sharedProblemDetails)
  {
    Allowed = allowed;
    SharedProblemDetails = sharedProblemDetails;
  }

  public bool Allowed { get; }
  public SharedProblemDetails? SharedProblemDetails { get; }

  public bool UseOrganizations { get; private init; }

  public static EntraSignInDecision Allow(bool useOrganizations = false) => new(true, null) { UseOrganizations = useOrganizations };

  public static EntraSignInDecision Refuse(SharedProblemDetails sharedProblemDetails)
  {
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);
    return new(false, sharedProblemDetails);
  }
}
