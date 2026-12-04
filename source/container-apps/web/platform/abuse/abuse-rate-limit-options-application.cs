#region Purpose
// Configurable app-level rate-limit windows for principal registration and payment-challenge paths.
#endregion

#region Design
// Section name "AbuseRateLimitOptions" (matches type name — AddFluentValidatedOptions binds by type name).
// Lives under platform/abuse (not a product Features.* slice): host abuse posture shared by identity
// registration and 402 challenge endpoints (task 104-015).
//
// EDGE VS APP:
//   - Edge (Cloudflare WAF / rate limits) is the outer volumetric ring — DDoS, crude IP floods.
//     Not a substitute for app Identity/402 law. Do not default-block all AI bots: agent-welcome
//     scoring depends on real discovery surfaces (robots.txt Content Signals, markdown twins,
//     auth.md, x402). Restore visitor IP behind Cloudflare if partitioning by client IP.
//   - App (this options + ASP.NET RateLimiter middleware) protects origin from mass register and
//     unpaid 402 challenge floods that already passed edge or hit the origin directly (local,
//     private path, misconfigured edge). Cheap rejection (structured 429) before ceremony work or
//     PaymentGate evaluation. Sybil defense stays in-app even if the CDN is perfect.
//   - Partition is per remote IP (Connection.RemoteIpAddress). True client IP behind shared ingress
//     requires PROXY protocol / trusted forwarded headers — until then all clients behind one hop
//     share a partition. That is accepted for v1: still bounds origin melt; edge handles multi-IP.
//
// Defaults are teachable production-ish sliding windows (common auth/API practice), not load-test
// ceilings. Operators raise/lower via config; tests PostConfigure tight limits to prove 429.
// Enabled=false switches both policies to no-op limiters without removing middleware wiring.
// PaymentChallenge: 402 bodies are cheap; still bound flood so origin cannot be melted by unpaid challenge spam.
// EntraTenantLookup: Admin domain-to-tenant lookup. Not a public existence oracle; still bounded per IP.
#endregion

namespace TimeWarp.Architecture.Abuse;

public sealed class AbuseRateLimitOptions
{
  public const string SectionName = "AbuseRateLimitOptions";

  public bool Enabled { get; set; } = true;

  [ConfigurationKeyName("PrincipalRegistration")]
  public SlidingWindowLimitOptions PrincipalRegistrationSlidingWindowLimitOptions { get; set; } = new()
  {
    PermitLimit = 10,
    WindowSeconds = 60,
    SegmentsPerWindow = 6,
  };

  [ConfigurationKeyName("PaymentChallenge")]
  public SlidingWindowLimitOptions PaymentChallengeSlidingWindowLimitOptions { get; set; } = new()
  {
    PermitLimit = 30,
    WindowSeconds = 60,
    SegmentsPerWindow = 6,
  };

  [ConfigurationKeyName("EntraTenantLookup")]
  public SlidingWindowLimitOptions EntraTenantLookupSlidingWindowLimitOptions { get; set; } = new()
  {
    PermitLimit = 20,
    WindowSeconds = 60,
    SegmentsPerWindow = 6,
  };
}

public sealed class SlidingWindowLimitOptions
{
  public int PermitLimit { get; set; }

  public int WindowSeconds { get; set; }

  public int SegmentsPerWindow { get; set; } = 6;
}
