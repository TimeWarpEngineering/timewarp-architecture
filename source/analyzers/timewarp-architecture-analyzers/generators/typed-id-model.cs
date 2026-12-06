#region Purpose
// Pipeline models for TypedIdSourceGenerator: one typed id, one [TypedId] declaration candidate,
// and the equatable EF-pass input.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal readonly record struct TypedIdModel(
  string Name,
  string FullyQualifiedName,
  string NamespaceName,
  string HintName,
  string Accessibility = "public");

internal readonly record struct TypedIdCandidate(TypedIdModel? TypedIdModel, string? InvalidName, Location? InvalidLocation);

internal sealed class TypedIdEfModel : IEquatable<TypedIdEfModel>
{
  public TypedIdEfModel(bool hasEf, ImmutableArray<TypedIdModel> ids)
  {
    HasEf = hasEf;
    Ids = ids;
  }

  public bool HasEf { get; }
  public ImmutableArray<TypedIdModel> Ids { get; }

  public bool Equals(TypedIdEfModel? other) =>
    other is not null && HasEf == other.HasEf && Ids.SequenceEqual(other.Ids);

  public override bool Equals(object? obj) => Equals(obj as TypedIdEfModel);

  public override int GetHashCode()
  {
    int hash = HasEf ? 17 : 31;
    foreach (TypedIdModel typedIdModel in Ids)
      hash = unchecked((hash * 397) ^ typedIdModel.FullyQualifiedName.GetHashCode(StringComparison.Ordinal));
    return hash;
  }
}
