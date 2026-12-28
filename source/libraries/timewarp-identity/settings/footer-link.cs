#region Purpose
// One ordered site footer entry. Blank addresses reserve a slot in the editor only.
#endregion

namespace TimeWarp.Identity;

public sealed record FooterLink(string Name, string Address, [property: System.Text.Json.Serialization.JsonPropertyName("Icon"), System.Text.Json.Serialization.JsonRequired] FooterIcon FooterIcon)
{
  public const int MaxLinks = 12;
  public const int MaxNameLength = 64;
  public const int MaxAddressLength = 2048;

  public static IReadOnlyList<FooterIcon> Icons { get; } = Array.AsReadOnly(Enum.GetValues<FooterIcon>());

  public static FooterLink[] Placeholders() =>
    Icons.Where(footerIcon => footerIcon != FooterIcon.Link).Select(footerIcon => new FooterLink(footerIcon.ToString(), "", footerIcon)).ToArray();

  public static bool IsValid(IReadOnlyList<FooterLink>? links) =>
    links is { Count: <= MaxLinks } && links.All(footerLink => footerLink is not null
      && IsValidName(footerLink.Name) && Enum.IsDefined(footerLink.FooterIcon) && IsValidAddress(footerLink.Address));

  public static bool IsValidName(string? name) =>
    !string.IsNullOrWhiteSpace(name) && name.Length <= MaxNameLength && !name.Any(char.IsControl);

  public static bool IsValidAddress(string? address) =>
    address is { Length: 0 } || (address is { Length: <= MaxAddressLength }
      && !address.Any(char.IsWhiteSpace)
      && !address.Any(char.IsControl)
      && Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)
      && uri.IsWellFormedOriginalString()
      && uri.Host.Length > 0
      && (uri.Scheme == Uri.UriSchemeHttps
        || (uri.Scheme == Uri.UriSchemeMailto && uri.UserInfo.Length > 0)));
}
