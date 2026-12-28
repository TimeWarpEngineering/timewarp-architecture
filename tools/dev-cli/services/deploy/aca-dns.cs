#region Purpose
// Match public DNS answers against the existing public app before deploying a custom hostname.
#endregion

#region Design
// Google Public DNS JSON gives us CNAME and TXT records without a local dig dependency.
// A flattened or proxied alias only returns addresses. Never follow a chain to accept it.
#endregion

namespace DevCli.Services;

internal sealed record AcaDns(string Host, string Fqdn, string VerificationId)
{
  internal string Instructions => $"CNAME {Host} → {Fqdn} (DNS only, disable proxy and flattening)\nTXT asuid.{Host} → {VerificationId}";

  internal string[] Problems(string cnameJson, string txtJson)
  {
    List<string> problems = [];
    if (!Answers(cnameJson, Host, 5).Any(value => string.Equals(value.TrimEnd('.'), Fqdn, StringComparison.OrdinalIgnoreCase)))
    {
      problems.Add($"Missing, wrong or proxied direct CNAME for {Host}.");
    }

    if (!Answers(txtJson, $"asuid.{Host}", 16).Any(value => value.Trim('"') == VerificationId))
    {
      problems.Add($"Missing or wrong verification TXT for asuid.{Host}.");
    }

    return [.. problems];
  }

  private static IEnumerable<string> Answers(string json, string owner, int type)
  {
    var responseJsonNode = JsonNode.Parse(json);
    if (responseJsonNode?["Status"]?.GetValue<int>() != 0 || responseJsonNode["Answer"] is not JsonArray answersJsonArray) yield break;

    foreach (JsonNode? answerJsonNode in answersJsonArray)
    {
      if (answerJsonNode?["type"]?.GetValue<int>() == type
        && string.Equals(answerJsonNode["name"]?.GetValue<string>().TrimEnd('.'), owner, StringComparison.OrdinalIgnoreCase)
        && answerJsonNode["data"]?.GetValue<string>() is { } value)
      {
        yield return value;
      }
    }
  }
}
