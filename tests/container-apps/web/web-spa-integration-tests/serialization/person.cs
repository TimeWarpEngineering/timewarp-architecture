#region Purpose
// Sample type the JSON serializer round-trip test reads and writes.
#endregion

namespace TimeWarp.Architecture.JsonSerializer.Tests;

internal class Person
{
  public DateTime? BirthDay { get; set; }
  public string FirstName { get; set; } = null!;
  public string LastName { get; set; } = null!;
}
