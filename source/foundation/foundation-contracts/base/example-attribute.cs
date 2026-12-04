#region Purpose
// Names a sample value for a contract property, published as the property's OpenAPI example.
#endregion

#region Design
// Contract text that a tool reads lives in an attribute, not an XML doc comment (task 562-002).
// [Description] carries the property's description; this carries its example. Value is the
// example as the wire writes it (a Guid as its string form). Foundation-server's OpenApiExample
// copies it onto the property's schema as a JSON string. A blank value is rejected, because an
// empty example documents nothing.
#endregion

namespace TimeWarp.Foundation.Features;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class ExampleAttribute : Attribute
{
  public string Value { get; }

  public ExampleAttribute(string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value);
    Value = value;
  }
}
