#region Purpose
// System.Text.Json factory that supplies EnumerationJsonConverter<T> for every Enumeration subclass.
#endregion

#region Design
// A factory rather than [JsonConverter] on the base class: System.Text.Json does not inherit a
// type-level JsonConverterAttribute from a base class, so one registration on the options
// (ContractSerializationDefaults.Apply) is what covers every subclass. The converter is closed
// over the declared type — a property declared as CorsPolicy resolves names against
// GetAll<CorsPolicy> even though each member's runtime type is a nested subclass.
#endregion

namespace TimeWarp.Foundation.Enumerations;

using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class EnumerationJsonConverterFactory : JsonConverterFactory
{
  public override bool CanConvert(Type typeToConvert) => typeof(Enumeration).IsAssignableFrom(typeToConvert);

  public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
    (JsonConverter)Activator.CreateInstance(typeof(EnumerationJsonConverter<>).MakeGenericType(typeToConvert))!;
}
