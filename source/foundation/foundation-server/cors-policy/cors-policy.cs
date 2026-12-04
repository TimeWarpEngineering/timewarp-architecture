#region Purpose
// Enumeration root for CORS policies; each member owns its own registration logic.
#endregion

#region Design
// An Enumeration class (not a string list) so a policy's name and its AddCors registration
// travel together — UseCors(policy.ToString) can never reference an unregistered name.
// Concrete policies live in cors-policies/ as partial-class members; the base Apply throws
// so a member that forgets to override fails loudly at startup, not silently at request time.
// Apply the particular Cors Policy, exposing additional response headers to the browser. gRPC-Web
// callers need the Grpc-* status headers exposed; pass them here instead of re-declaring a
// duplicate AllowAnyOrigin policy at the host. Override in the instances of CorsPolicy. Header
// names added via WithExposedHeaders. Empty leaves the policy unchanged.
#endregion

namespace TimeWarp.Foundation.CorsPolicies;

public partial class CorsPolicy : Enumeration
{
  public static readonly CorsPolicy AnyCorsPolicy = new AnyPolicy();

  public static readonly CorsPolicy ExampleCorsPolicy = new ExamplePolicy();

  private CorsPolicy(int value, string name, List<string>? alternateCodes = null)
    : base(value, name, alternateCodes) { }

  public virtual void Apply(IServiceCollection serviceCollection)
  {
    Apply(serviceCollection, exposedHeaders: []);
  }

  public virtual void Apply(IServiceCollection serviceCollection, params string[] exposedHeaders)
  {
    throw new InvalidOperationException();
  }
}
