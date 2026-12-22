#region Purpose
// Code-first gRPC response carrying the fabricated superhero batch back to the client.
#endregion

#region Design
// The public property is Collection of SuperheroDto, not List. CA1002 rejects a public List of T.
// The name ends in Collection so the type stem stays on the identifier. protobuf-net leaves a
// missing repeated Collection null, and an empty batch omits the field, so the wire member is the
// private List it already constructs. ProtoMember 1, named Superheros, stays that repeated field.
// The property wraps the list, so an absent field still enumerates empty. Callers enumerate it.
#endregion

namespace TimeWarp.Architecture.Features.Superheros;

[ProtoContract]
public class SuperheroResponse
{
  [ProtoMember(1, Name = "Superheros")]
  private List<SuperheroDto>? superheroList;

  public required System.Collections.ObjectModel.Collection<SuperheroDto> SuperheroCollection
  {
    get
    {
      superheroList ??= [];
      return new System.Collections.ObjectModel.Collection<SuperheroDto>(superheroList);
    }
    init => superheroList = [.. value];
  }
}
