#region Purpose
// One protected-secret row: name, purpose, ciphertext, display suffix, and who set it.
#endregion

#region Design
// ProtectedSecretsModel generates the row, private constructor and EF mapping.
// The EF store is the only writer. It supplies ciphertext protected for the row's
// purpose. Create fixes the name and Replace updates the payload and audit fields.
#endregion

namespace TimeWarp.Architecture.Secrets;

public sealed partial class ProtectedSecret
{
  public static ProtectedSecret Create(
    string name,
    string purpose,
    string ciphertext,
    string suffix,
    DateTimeOffset setAt,
    PrincipalId setByPrincipalId) =>
    new(
      Require(name, nameof(name)),
      Require(purpose, nameof(purpose)),
      Require(ciphertext, nameof(ciphertext)),
      Require(suffix, nameof(suffix)),
      setAt,
      setByPrincipalId);

  public void Replace(
    string purpose,
    string ciphertext,
    string suffix,
    DateTimeOffset setAt,
    PrincipalId setByPrincipalId)
  {
    Purpose = Require(purpose, nameof(purpose));
    Ciphertext = Require(ciphertext, nameof(ciphertext));
    Suffix = Require(suffix, nameof(suffix));
    SetAt = setAt;
    SetByPrincipalId = setByPrincipalId;
  }

  private static string Require(string value, string name)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
    return value;
  }
}
