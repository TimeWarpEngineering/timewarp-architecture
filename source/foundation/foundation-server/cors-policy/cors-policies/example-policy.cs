#region Purpose
// Template exemplar of a restricted-origin CORS policy for template consumers to copy and adapt.
#endregion

#region Design
// Shows the shape a production policy needs: explicit origin allowlist per environment plus
// AllowCredentials (which legally requires named origins, unlike AnyPolicy).
// The class is private — consumers reach it only through CorsPolicy.Example — so the policy
// surface stays the enumeration, not a zoo of public subclasses.
// Origins are placeholders; replace them when instantiating the template.
#endregion

#region Open Questions
// Q1 (2026-12-03, implementer): Apply: #TODO add all of your domains we are using localhost here
#endregion

namespace TimeWarp.Foundation.CorsPolicies;

public partial class CorsPolicy
{
  private class ExamplePolicy : CorsPolicy
  {
    public ExamplePolicy() : base(0, "Example.id") { }

    public override void Apply(IServiceCollection serviceCollection)
    {
      serviceCollection.AddCors
      (
        corsOptions =>
          corsOptions.AddPolicy
          (
            CorsPolicy.ExampleCorsPolicy.Name,
            corsPolicyBuilder =>
            {
              string[] allowedDomains = new[]
              {
                "https://localhost:5060",
                "http://localhost:5061",

                "https://example.azurewebsites.net",

                "https://YourApp.Example.com"
              };

              corsPolicyBuilder
                .WithOrigins(allowedDomains)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
            }
          )
      );
    }
  }
}
