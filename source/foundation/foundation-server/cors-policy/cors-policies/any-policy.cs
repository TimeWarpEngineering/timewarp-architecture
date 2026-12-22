#region Purpose
// CorsPolicy member that disables cross-origin restrictions entirely.
#endregion

#region Design
// Exists for development and same-trust-boundary deployments where origin lists add friction
// without security value. Deliberately omits AllowCredentials — the browser forbids combining
// wildcard origins with credentials; use ExamplePolicy's shape when credentials are needed.
// Apply(serviceCollection, exposedHeaders) is the gRPC-Web path: same wildcard policy plus
// WithExposedHeaders for Grpc-Status / Grpc-Message / Grpc-Encoding / Grpc-Accept-Encoding.
#endregion

namespace TimeWarp.Foundation.CorsPolicies;

public partial class CorsPolicy
{
  public class AnyPolicy : CorsPolicy
  {
    public AnyPolicy() : base(value: 0, name: "Any") { }

    public override void Apply(IServiceCollection serviceCollection, params string[] exposedHeaders)
    {
      serviceCollection.AddCors
      (
        corsOptions =>
          corsOptions.AddPolicy
          (
            CorsPolicy.AnyCorsPolicy.Name,
            corsPolicyBuilder =>
            {
              corsPolicyBuilder
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();

              if (exposedHeaders is { Length: > 0 })
              {
                corsPolicyBuilder.WithExposedHeaders(exposedHeaders);
              }
            }
          )
      );
    }
  }
}
