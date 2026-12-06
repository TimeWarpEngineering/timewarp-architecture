#region Purpose
// Stable identity of one todo item.
#endregion

#region Design
// [TypedId] generates the house Guid surface (Value/New/From, fail-closed JSON) so a
// todo item id cannot be passed where a TodoListId is required.
// This file compiles into web-ids, which web-contracts references, so the todo contracts and
// routes ({TodoItemId:TodoItemId}) and the SPA use this type. On the wire it is the Guid string.
#endregion

namespace TimeWarp.Architecture.Features.TodoItems;

[TypedId]
public readonly partial record struct TodoItemId;
