#region Purpose
// One ordered site footer entry. Blank addresses reserve a slot in the editor only.
#endregion

namespace TimeWarp.Identity;

public sealed record FooterLink(string Name, string Address, string Icon)
{
  public const int MaxLinks = 12;
  public const int MaxNameLength = 64;
  public const int MaxAddressLength = 2048;

  public static IReadOnlyList<string> Icons { get; } =
    Array.AsReadOnly<string>(["GitHub", "X", "Discord", "LinkedIn", "YouTube", "Email", "Link"]);

  public static FooterLink[] Placeholders() =>
    Icons.Where(icon => icon != "Link").Select(icon => new FooterLink(icon, "", icon)).ToArray();

  public static bool IsValid(IReadOnlyList<FooterLink>? links) =>
    links is { Count: <= MaxLinks } && links.All(footerLink => footerLink is not null
      && !string.IsNullOrWhiteSpace(footerLink.Name)
      && footerLink.Name.Length <= MaxNameLength
      && !footerLink.Name.Any(char.IsControl)
      && Icons.Contains(footerLink.Icon)
      && IsValidAddress(footerLink.Address));

  private static bool IsValidAddress(string? address) =>
    address is { Length: 0 } || (address is { Length: <= MaxAddressLength }
      && !address.Any(char.IsWhiteSpace)
      && !address.Any(char.IsControl)
      && Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)
      && uri.IsWellFormedOriginalString()
      && uri.Host.Length > 0
      && (uri.Scheme == Uri.UriSchemeHttps
        || (uri.Scheme == Uri.UriSchemeMailto && uri.UserInfo.Length > 0)));
}
