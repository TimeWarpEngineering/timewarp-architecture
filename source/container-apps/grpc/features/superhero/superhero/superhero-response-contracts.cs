#region Purpose
// Code-first gRPC response carrying the fabricated superhero batch back to the client.
#endregion

#region Design
// The public property is Collection of SuperheroDto, not List. CA1002 rejects a public List of T.
// The name ends in Collection so the type stem stays on the identifier. ProtoMember 1, named
// Superheros, stays that repeated field. protobuf-net leaves a missing repeated field null, and an
// empty batch omits the field, so the initializer keeps an absent field empty. Callers enumerate it.
#endregion

namespace TimeWarp.Architecture.Features.Superheros;

[ProtoContract]
public class SuperheroResponse
{
  [ProtoMember(1, Name = "Superheros")]
  public required System.Collections.ObjectModel.Collection<SuperheroDto> SuperheroCollection { get; init; } = [];
}
