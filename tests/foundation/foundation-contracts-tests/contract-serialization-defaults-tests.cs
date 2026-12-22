#region Purpose
// Contract-seam options keep Enumeration out of contracts: no Enumeration converter is registered.
#endregion

namespace ContractSerializationDefaults_;

internal class Apply_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Apply_Given_>();

  public static Task Options_Should_Not_Register_An_Enumeration_Converter()
  {
    ContractSerializationDefaults.JsonSerializerOptions.Converters
      .Any(jsonConverter => jsonConverter.GetType().Name == "EnumerationJsonConverterFactory")
      .ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Options_Should_Register_The_String_Enum_Converter_Once()
  {
    JsonSerializerOptions jsonSerializerOptions = new();
    ContractSerializationDefaults.Apply(jsonSerializerOptions);
    ContractSerializationDefaults.Apply(jsonSerializerOptions);
    jsonSerializerOptions.Converters.OfType<JsonStringEnumConverter>().Count().ShouldBe(1);
    return Task.CompletedTask;
  }
}
