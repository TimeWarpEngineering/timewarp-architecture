#region Purpose
// One protected-secret row: name, purpose, ciphertext, display suffix, and who set it.
#endregion

#region Design
// Not an aggregate. The EF store is the only writer. Ciphertext is Data Protection output for the
// row's purpose; this type never sees the plaintext. A private constructor plus Replace keeps the
// setters off the public surface. The site chat target is one row; each user target adds a row, not a column.
// ProtectedSecret: One named secret protected at rest. The plaintext is not a property.
#endregion

namespace TimeWarp.Architecture.Secrets;

public sealed class ProtectedSecret
{
  private ProtectedSecret()
  {
    Name = "";
    Purpose = "";
    Ciphertext = "";
    Suffix = "";
  }

  public string Name { get; private set; }

  public string Purpose { get; private set; }

  public string Ciphertext { get; private set; }

  public string Suffix { get; private set; }

  public DateTimeOffset SetAt { get; private set; }

  public PrincipalId SetByPrincipalId { get; private set; }

  public static ProtectedSecret Create(
    string name,
    string purpose,
    string ciphertext,
    string suffix,
    DateTimeOffset setAt,
    PrincipalId setByPrincipalId)
  {
    ProtectedSecret rowProtectedSecret = new();
    rowProtectedSecret.Name = Require(name, nameof(name));
    rowProtectedSecret.Replace(purpose, ciphertext, suffix, setAt, setByPrincipalId);
    return rowProtectedSecret;
  }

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
