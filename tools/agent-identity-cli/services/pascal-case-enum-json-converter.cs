#region Purpose
// PascalCase string enums that reject numeric values, for the agent CLI wire JSON.
#endregion

#region Design
// ContractSerializationDefaults writes enum names ("Agent", "Keyed") and rejects integers.
// The non-generic JsonStringEnumConverter needs runtime code generation. Each generic
// converter is constructed with allowIntegerValues false and no naming policy, so the
// source generator can emit the metadata without reflection.
#endregion

namespace AgentIdentityCli.Services;

internal sealed class PascalCaseEnumJsonConverter : JsonConverterFactory
{
  public override bool CanConvert(Type typeToConvert) =>
    typeToConvert == typeof(PrincipalKind) || typeToConvert == typeof(TrustTier);

  public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
  {
    if (typeToConvert == typeof(PrincipalKind))
    {
      return new JsonStringEnumConverter<PrincipalKind>(namingPolicy: null, allowIntegerValues: false)
        .CreateConverter(typeToConvert, options);
    }

    if (typeToConvert == typeof(TrustTier))
    {
      return new JsonStringEnumConverter<TrustTier>(namingPolicy: null, allowIntegerValues: false)
        .CreateConverter(typeToConvert, options);
    }

    throw new NotSupportedException(typeToConvert.FullName);
  }
}
