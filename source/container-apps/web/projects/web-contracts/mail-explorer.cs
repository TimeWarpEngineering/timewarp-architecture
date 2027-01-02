#region Purpose
// Browser-only Development capture session and local simulation views.
#endregion

namespace TimeWarp.Architecture.Features;

public static class MailExplorer
{
  public const string Route = "/Developer/MailExplorer";
  public const string SessionPath = Route + "/session";

  [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<Operation>))]
  public enum Operation { Read, Start, Clear, Compose, Reply, Replay }

  public sealed record Request(Operation Operation, Guid Parent = default, string? Address = null,
    string? Subject = null, string? Text = null, bool InvalidToken = false);

  public sealed record View(bool Enabled, bool Active, Message[] Messages, string? Notice = null);

  public sealed record Message(Guid Key, Guid? Parent, DateTimeOffset At, string Source, string From,
    string To, string Subject, string Text, string? Html, string? ReplyTo, string MessageId,
    string? InReplyTo, string[] References, string[] Attachments, string Outcome, string? SimulationAddress);
}
