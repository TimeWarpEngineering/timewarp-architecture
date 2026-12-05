#region Purpose
// Marks a list or search query contract as a resource type the Ask composer can reference with @.
#endregion

#region Design
// A resource type is a list query, not a page fact. The attribute goes on the outer
// [ApiEndpoint] contract class beside [EndpointAuthorize]. The query runs as the signed-in
// user, so that policy decides which types a person may list and which items come back; a
// token grants nothing, and the server re-authorizes every action that later uses the id.
// Shape (TWA0033, ReferenceableResourceAnalyzer): the nested Query has a settable string Search;
// the nested Response has an enumerable ItemsProperty (default "Items"); each item has IdProperty,
// whose type is a [TypedId] struct or Guid, and LabelProperty, a string. Prefix is lowercase
// letters, digits, and '-', starts with a letter, and is unique (TWA0034). The SPA's
// ResourceReferenceRegistryGenerator emits the @ type list from every marked contract, so the
// registry is never hand-maintained. Property names are strings so a contract can use nameof on
// its nested item type. AgentIdReferenceAnalyzer (TWA0055) requires one of these for every typed
// id an agent-visible [CatalogAction] takes, unless that id is [HandlerStamped(reason)].
#endregion

namespace TimeWarp.Architecture.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ReferenceableResourceAttribute : Attribute
{
  public ReferenceableResourceAttribute(string prefix, string displayName)
  {
    Prefix = prefix;
    DisplayName = displayName;
  }

  public string Prefix { get; }

  public string DisplayName { get; }

  public string IdProperty { get; set; } = "";

  public string LabelProperty { get; set; } = "";

  public string ItemsProperty { get; set; } = "Items";
}
