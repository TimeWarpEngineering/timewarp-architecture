#region Purpose
// Settings-slice port: does the in-app assistant have a chat target the whole site can use?
#endregion

#region Design
// Task 635. The assistant-no-chat-target Setup row needs one fact the settings slice does not own:
// whether a host AI configuration (AI:Endpoint, AI:Model, AI:ApiKey) or a stored site chat target
// exists. The agent-chat slice answers it (AssistantChatTargetCheck) with the same reads Ask
// uses, minus the person's own key: a personal key answers only that person, so it does not make
// the assistant set up for the site. The Development and Testing fake upstream counts, as it does
// for Ask. The port keeps the settings handlers off the agent-chat types, and a host-free test
// stubs one method.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

public interface IAssistantChatTargetCheck
{
  Task<bool> HasChatTargetAsync(CancellationToken cancellationToken);
}
