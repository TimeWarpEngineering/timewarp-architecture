#region Purpose
// The first sentence of the Ask instructions, which names the assistant. Shared by the SPA and the relay.
#endregion

#region Design
// AgentAskInstructions.Identity builds the sentence from For. The relay (AnswerScope) finds its
// end with LengthAt to insert the scope text right after it, the order task 509 measured, so
// the two cannot drift. LengthAt matches the shape, not one stored name, so a rename between the
// page load and the turn still matches. The name between Opening and Closing must be 1 to
// AssistantNameRules.MaxLength characters with no line break; anything else is not the sentence
// and LengthAt returns 0.
// Closing ends with a space so the next paragraph follows without a separator.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class AssistantIdentitySentence
{
  public const string Opening = "You are ";

  public const string Closing = ", the assistant built into this app. When you introduce yourself, use that name. ";

  public static string For(string assistantName) => Opening + assistantName + Closing;

  public static int LengthAt(string? instructions)
  {
    if (instructions?.StartsWith(Opening, StringComparison.Ordinal) != true)
    {
      return 0;
    }

    int closingIndex = instructions.IndexOf(Closing, Opening.Length, StringComparison.Ordinal);
    int nameLength = closingIndex - Opening.Length;
    if (closingIndex < 0 || nameLength is < 1 or > AssistantNameRules.MaxLength)
    {
      return 0;
    }

    if (instructions.AsSpan(Opening.Length, nameLength).ContainsAny('\n', '\r'))
    {
      return 0;
    }

    return closingIndex + Closing.Length;
  }
}
