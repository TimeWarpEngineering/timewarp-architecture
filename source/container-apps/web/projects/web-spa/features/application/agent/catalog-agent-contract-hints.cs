#region Purpose
// Reads the TimeWarp.Contracts tool hints (title, destructive, open-world) for a catalog action that sends a contract.
#endregion

#region Design
// The contracts generator emits OperationTitle, OperationDestructive, and OperationOpenWorld as
// constants on the request only when the contract states them (task 391). Those constants are the
// one source; nothing here restates a hint. An action maps to a contract when its ActionSet holds a
// handler whose generic base names the Action first and a request that has an OperationName
// constant (DefaultApiHandler<Action, TRequest, TResponse>, hand-written or [ContractState]). An
// action with no such handler, or a request without [Operation], has no contract hints: For
// returns null. An unset hint stays null.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogAgentContractHints
{
  public sealed record Hints(Type RequestType, string? Title, bool? DestructiveHint, bool? OpenWorldHint);

  private const string OperationNameField = "OperationName";
  private const string OperationTitleField = "OperationTitle";
  private const string OperationDestructiveField = "OperationDestructive";
  private const string OperationOpenWorldField = "OperationOpenWorld";

  public static Hints? For(Type actionType)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    Type? requestType = RequestType(actionType);
    if (requestType is null)
    {
      return null;
    }

    return new Hints
    (
      requestType,
      Constant(requestType, OperationTitleField) as string,
      Constant(requestType, OperationDestructiveField) as bool?,
      Constant(requestType, OperationOpenWorldField) as bool?
    );
  }

  private static Type? RequestType(Type actionType)
  {
    Type? actionSetType = actionType.DeclaringType;
    if (actionSetType is null)
    {
      return null;
    }

    foreach (Type nestedType in actionSetType.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
    {
      for (Type? baseType = nestedType.BaseType; baseType is not null; baseType = baseType.BaseType)
      {
        if (!baseType.IsGenericType)
        {
          continue;
        }

        Type[] genericArgumentTypes = baseType.GetGenericArguments();
        if (genericArgumentTypes.Length < 2 || genericArgumentTypes[0] != actionType)
        {
          continue;
        }

        foreach (Type genericArgumentType in genericArgumentTypes)
        {
          if (Constant(genericArgumentType, OperationNameField) is string)
          {
            return genericArgumentType;
          }
        }
      }
    }

    return null;
  }

  private static object? Constant(Type type, string name) =>
    type.GetField(name, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true } fieldInfo
      ? fieldInfo.GetRawConstantValue()
      : null;
}
