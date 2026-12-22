#region Purpose
// Host-free proof that SuperheroResponse keeps the repeated protobuf field when the collection is not a List.
#endregion

#region Design
// The list-shaped twin is internal, so CA1002 does not apply, and it uses the same ProtoMember 1.
// Equal bytes plus a cross-read each way is the wire-shape check. AddRange is the client caller.
// BirthDate stays DataFormat.WellKnown on SuperheroDto. No host: this class has no SetupOnce.
#endregion

namespace SuperheroResponse_;

internal class Wire_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Wire_>();

  public static Task Collection_And_List_Write_The_Same_Bytes_And_Cross_Read()
  {
    SuperheroDto firstSuperheroDto = Hero("1", "Ada", "Analysis", 36, new DateTime(1990, 1, 2, 0, 0, 0, DateTimeKind.Utc));
    SuperheroDto secondSuperheroDto = Hero("2", "Grace", "Compilation", 45, new DateTime(1981, 3, 4, 0, 0, 0, DateTimeKind.Utc));

    SuperheroResponse populatedSuperheroResponse = new()
    {
      SuperheroCollection = new System.Collections.ObjectModel.Collection<SuperheroDto> { firstSuperheroDto, secondSuperheroDto },
    };
    ListShapedSuperheroResponse populatedListShapedSuperheroResponse = new()
    {
      SuperheroList = [Clone(firstSuperheroDto), Clone(secondSuperheroDto)],
    };

    byte[] collectionBytes = Serialize(populatedSuperheroResponse);
    byte[] listBytes = Serialize(populatedListShapedSuperheroResponse);
    collectionBytes.ShouldBe(listBytes);

    SuperheroResponse crossReadSuperheroResponse = ProtoBuf.Serializer.Deserialize<SuperheroResponse>(new System.IO.MemoryStream(listBytes));
    ListShapedSuperheroResponse crossReadListShapedSuperheroResponse = ProtoBuf.Serializer.Deserialize<ListShapedSuperheroResponse>(new System.IO.MemoryStream(collectionBytes));
    SameHeroes(crossReadSuperheroResponse.SuperheroCollection, populatedSuperheroResponse.SuperheroCollection).ShouldBeTrue();
    SameHeroes(crossReadListShapedSuperheroResponse.SuperheroList, populatedListShapedSuperheroResponse.SuperheroList).ShouldBeTrue();

    List<SuperheroDto> clientList = [];
    clientList.AddRange(crossReadSuperheroResponse.SuperheroCollection);
    clientList.Count.ShouldBe(2);
    clientList[0].Name.ShouldBe("Ada");
    clientList[1].BirthDate.ShouldBe(secondSuperheroDto.BirthDate);

    SuperheroResponse emptySuperheroResponse = new()
    {
      SuperheroCollection = new System.Collections.ObjectModel.Collection<SuperheroDto>(),
    };
    byte[] emptyBytes = Serialize(emptySuperheroResponse);
    emptyBytes.ShouldBe(Serialize(new ListShapedSuperheroResponse()));
    ProtoBuf.Serializer.Deserialize<SuperheroResponse>(new System.IO.MemoryStream(emptyBytes)).SuperheroCollection.Count.ShouldBe(0);

    return Task.CompletedTask;
  }

  private static SuperheroDto Hero(string id, string name, string power, int age, DateTime birthDate) =>
    new()
    {
      Id = id,
      Name = name,
      Power = power,
      Age = age,
      BirthDate = birthDate,
    };

  private static SuperheroDto Clone(SuperheroDto superheroDto) =>
    Hero(superheroDto.Id!, superheroDto.Name!, superheroDto.Power!, superheroDto.Age, superheroDto.BirthDate);

  private static byte[] Serialize<T>(T value)
  {
    System.IO.MemoryStream memoryStream = new();
    ProtoBuf.Serializer.Serialize(memoryStream, value);
    return memoryStream.ToArray();
  }

  private static bool SameHeroes(
    System.Collections.Generic.IReadOnlyList<SuperheroDto> left,
    System.Collections.Generic.IReadOnlyList<SuperheroDto> right)
  {
    if (left.Count != right.Count) return false;
    for (int index = 0; index < left.Count; index++)
    {
      if (left[index].Id != right[index].Id) return false;
      if (left[index].Name != right[index].Name) return false;
      if (left[index].Power != right[index].Power) return false;
      if (left[index].Age != right[index].Age) return false;
      if (left[index].BirthDate != right[index].BirthDate) return false;
    }

    return true;
  }

  [ProtoBuf.ProtoContract]
  private sealed class ListShapedSuperheroResponse
  {
    [ProtoBuf.ProtoMember(1, Name = "Superheros")]
    public List<SuperheroDto> SuperheroList { get; set; } = [];
  }
}
