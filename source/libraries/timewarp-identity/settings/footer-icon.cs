#region Purpose
// The editor, wire contract and stored JSON use the same names for local footer icons.
#endregion

namespace TimeWarp.Identity;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<FooterIcon>))]
public enum FooterIcon
{
  GitHub,
  X,
  Discord,
  LinkedIn,
  YouTube,
  Email,
  Link
}
