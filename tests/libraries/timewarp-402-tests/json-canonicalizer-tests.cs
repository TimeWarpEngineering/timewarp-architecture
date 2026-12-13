#region Purpose
// RFC 8785 JCS: member order by UTF-16 code units, minimal string escapes, and ECMAScript number text.
#endregion

#region Design
// Expected strings are the RFC 8785 examples (section 3.2.3 sorting, appendix B numbers) and the
// draft-httpauth-payment-01 request vector, so the MPP request and opaque bytes match other
// implementations byte for byte.
#endregion

namespace JsonCanonicalizer_;

internal class Canonicalize
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Canonicalize>();

  public static Task Sorts_members_by_utf16_code_units_and_drops_whitespace()
  {
    JsonNode jsonNode = JsonNode.Parse("{\"\\u20ac\": 1, \"\\r\": 2, \"\\ufb33\": 3, \"1\": 4, \"\\ud83d\\ude00\": 5, \"\\u0080\": 6, \"\\u00f6\": 7}")!;

    string canonical = JsonCanonicalizer.Canonicalize(jsonNode);

    canonical.ShouldBe("{\"\\r\":2,\"1\":4,\"\u0080\":6,\"\u00f6\":7,\"\u20ac\":1,\"\ud83d\ude00\":5,\"\ufb33\":3}");
    return Task.CompletedTask;
  }

  public static Task Escapes_only_quote_backslash_and_controls()
  {
    JsonObject jsonObject = new() { ["s"] = "q\"b\\n\n t\t c\u0001 / é" };

    JsonCanonicalizer.Canonicalize(jsonObject).ShouldBe("{\"s\":\"q\\\"b\\\\n\\n t\\t c\\u0001 / é\"}");
    return Task.CompletedTask;
  }

  public static Task Formats_numbers_like_ecmascript()
  {
    JsonCanonicalizer.Canonicalize(JsonNode.Parse("[0, -0, 1e-7, 1e21, 1e20, 333333333.3333333, 4.50, 2e-3, 0.000001, 9007199254740992, -1.5, 5e-324]"))
      .ShouldBe("[0,0,1e-7,1e+21,100000000000000000000,333333333.3333333,4.5,0.002,0.000001,9007199254740992,-1.5,5e-324]");
    return Task.CompletedTask;
  }

  public static Task Nested_objects_and_literals()
  {
    JsonCanonicalizer.Canonicalize(JsonNode.Parse("{ \"b\": [true, false, null], \"a\": { \"d\": 1, \"c\": \"x\" } }"))
      .ShouldBe("{\"a\":{\"c\":\"x\",\"d\":1},\"b\":[true,false,null]}");
    return Task.CompletedTask;
  }

  public static Task Spec_request_vector_encodes_to_the_draft_value()
  {
    MppRail.EncodeJson(new JsonObject { ["amount"] = "1000000" }).ShouldBe("eyJhbW91bnQiOiIxMDAwMDAwIn0");
    MppRail.EncodeJson(new JsonObject { ["pi"] = "pi_123" }).ShouldBe("eyJwaSI6InBpXzEyMyJ9");
    return Task.CompletedTask;
  }
}
