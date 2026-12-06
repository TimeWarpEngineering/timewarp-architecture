#region Purpose
// Canonical UTF-8 join key for EntraAccount credentials: "{tid}:{oid}" lowercase GUID D-format.
#endregion

#region Design
// Join key is tid:oid, never email, UPN, or OIDC sub (RFC 219 D2). Encode always emits lowercase
// Guid "D" form so unique (Type, Handle) cannot split the same account across casings.
// TryDecode accepts only that canonical encoding (uppercase / other Guid formats fail).
// Library stays Graph-free — no Graph types, no UPN lookup.
// EntraAccountHandle: Canonical UTF-8 EntraAccount join key {tid}:{oid} (lowercase GUID D-format) —
// never email, UPN, or sub.
#endregion

namespace TimeWarp.Identity;

public static class EntraAccountHandle
{
  private const int GuidDLength = 36;
  private const int CanonicalLength = GuidDLength + 1 + GuidDLength;

  public static byte[] Encode([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId)
  {
    string text = $"{tenantId:D}:{objectId:D}";
    return Encoding.UTF8.GetBytes(text);
  }

  public static bool TryDecode(ReadOnlySpan<byte> handle, [ExternalId("Microsoft Entra mints the tenant id.")] out Guid tenantId, [ExternalId("Microsoft Entra mints the object id (oid claim).")] out Guid objectId)
  {
    tenantId = default;
    objectId = default;

    if (handle.Length != CanonicalLength || handle[GuidDLength] != (byte)':')
    {
      return false;
    }

    if (!Ascii.IsValid(handle))
    {
      return false;
    }

    string text = Encoding.UTF8.GetString(handle);
    if (!Guid.TryParseExact(text.AsSpan(0, GuidDLength), "D", out tenantId)
        || !Guid.TryParseExact(text.AsSpan(GuidDLength + 1), "D", out objectId))
    {
      tenantId = default;
      objectId = default;
      return false;
    }

    if (!text.Equals($"{tenantId:D}:{objectId:D}", StringComparison.Ordinal))
    {
      tenantId = default;
      objectId = default;
      return false;
    }

    return true;
  }
}
