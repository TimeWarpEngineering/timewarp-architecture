#region Purpose
// Signals that a UI-configured chat-target connection was refused because the resolved address is not public.
#endregion

#region Design
// The message is ChatTargetOutboundAddress.BlockedMessage. HttpRequestException is the type HttpClient
// already surfaces from ConnectCallback, so the probe and the completion path can unwrap it without
// a second catch for a private type. The message never includes an address.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public sealed class ChatTargetOutboundBlockedException : HttpRequestException
{
  public ChatTargetOutboundBlockedException()
    : base(ChatTargetOutboundAddress.BlockedMessage)
  {
  }
}
