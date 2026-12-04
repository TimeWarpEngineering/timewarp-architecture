#region Purpose
// ContractSerializationDefaults.Options round-trip on a simple POCO (no Aspire host).
#endregion

namespace JsonSerializerOptions_;

internal class JsonSerializer_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<JsonSerializer_Should>();

  public static Task SerializeAndDeserializePerson()
  {
    JsonSerializerOptions jsonSerializerOptions = ContractSerializationDefaults.JsonSerializerOptions;
    var person = new Person { FirstName = "Steve", LastName = "Cramer", BirthDay = new DateTime(1967, 09, 27) };
    string json = JsonSerializer.Serialize(person, jsonSerializerOptions);
    Person parsedPerson = JsonSerializer.Deserialize<Person>(json, jsonSerializerOptions)!;
    parsedPerson.BirthDay.ShouldBe(person.BirthDay);
    parsedPerson.FirstName.ShouldBe(person.FirstName);
    parsedPerson.LastName.ShouldBe(person.LastName);
    return Task.CompletedTask;
  }
}
