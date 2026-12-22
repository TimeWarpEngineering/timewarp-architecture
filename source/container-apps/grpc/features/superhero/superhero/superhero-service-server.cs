#region Purpose
// Demo implementation of ISuperheroService that fabricates random superheroes.
#endregion

#region Design
// Exists to exercise the code-first gRPC + gRPC-Web path end to end from the Blazor client; no persistence —
// results are random per call by design, so callers must not expect stable data across requests.
// Template consumers replace this body with a real implementation while keeping the shared
// ISuperheroService contract, which clients bind to directly.
// Internal. program.cs maps it with MapGrpcService in this assembly.
// GenerateName: b starts at 2: the first consonant+vowel pair is already in the name.
#endregion

namespace TimeWarp.Architecture.Features.Superheros;

internal sealed class SuperheroService : ISuperheroService
{
  private readonly string[] Powers =
   [
    "Super Maggots",
    "Eat Anything",
    "Super Learning",
    "Explosive Farting",
    "Poison Generation",
    "Flight",
    "Invisibility",
    "Super Strength",
    "Fire Manipulation",
    "Super Speed",
    "Telepathy",
    "Hard Light Constructs",
    "Invulnerability",
    "Telekinesis",
    "Shapeshifting"
  ];

  public static string GenerateName(int length)
  {
    var random = new Random();
    string[] consonants = { "b", "c", "d", "f", "g", "h", "j", "k", "l", "m", "l", "n", "p", "q", "r", "s", "sh", "zh", "t", "v", "w", "x" };
    string[] vowels = { "a", "e", "i", "o", "u", "ae", "y" };
    string name = "";
    name += consonants[random.Next(consonants.Length)].ToUpper();
    name += vowels[random.Next(vowels.Length)];
    for (int b = 2; b < length; b += 2)
    {
      name += consonants[random.Next(consonants.Length)];
      name += vowels[random.Next(vowels.Length)];
    }

    return name;
  }
  public List<int> SuperheroIds = [];
  public Task<SuperheroResponse> GetSuperheroAsync
  (
    SuperheroRequest superheroRequest,
    CallContext callContext = default
  )
  {
    System.Collections.ObjectModel.Collection<SuperheroDto> heroCollection = new();
    var randonmRandom = new Random();
    for (int heroNumber = 1; heroNumber <= superheroRequest.NumberOfHeros; heroNumber++)
    {
      int randomAge = randonmRandom.Next(10, 35);
      heroCollection.Add(new SuperheroDto()
      {
        Id = heroNumber.ToString(),
        Name = GenerateName(randonmRandom.Next(3, 6)),
        Power = Powers[randonmRandom.Next(0, Powers.Length)],
        Age = randomAge,
        BirthDate = DateTime.Now.AddYears(randomAge * -1)
      }
      );
    }

    var superheroResponse = new SuperheroResponse()
    {
      SuperheroCollection = heroCollection
    };
    return Task.FromResult(superheroResponse);
  }
}
