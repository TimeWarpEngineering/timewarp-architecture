#region Purpose
// Classify recipient and body for the host's fallback erasing redactor without referencing Aspire.
#endregion

namespace TimeWarp.Mail;

[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class PrivateMailDataAttribute : DataClassificationAttribute
{
  public PrivateMailDataAttribute() : base(new DataClassification("TimeWarp.Mail", "Private")) { }
}
