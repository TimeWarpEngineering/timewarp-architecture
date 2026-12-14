#region Purpose
// Operator settings for the document-level MPP discovery metadata: the x-service-info categories on GET /openapi.json.
#endregion

#region Design
// Section name "MppDiscoveryOptions" (matches type name: AddFluentValidatedOptions binds by type
// name). draft-payment-discovery-01 section 4.3 defines a top-level x-service-info with
// free-form categories (lowercase, hyphenated, at most 5 for registries). Categories describe the
// whole service, not one paid surface, so they live here and not in a surface's MppSettings. An
// empty list (the template default) emits no x-service-info. The draft's docs links need absolute
// URLs, and this document is served on every request origin, so they are not emitted.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppDiscoveryOptions
{
  public const string SectionName = "MppDiscoveryOptions";

  public const int MaxCategories = 5;

  public List<string> Categories { get; set; } = [];
}
