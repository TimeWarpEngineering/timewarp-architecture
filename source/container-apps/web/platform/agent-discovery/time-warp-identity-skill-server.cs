#region Purpose
// Renders the timewarp-identity agent skill: this host's agent-key ceremony around the TimeWarp.Identity protocol text.
#endregion

#region Design
// Task 628. The protocol words (formats, signed-data domains, token rules, key custody, the two
// clients) are AgentKeySkillProtocol in TimeWarp.Identity. This file adds only host facts: the
// product name, the ceremony and related routes read from the contracts' [ApiRoute]s
// (ContractRoute), the scopes this host accepts (AgentScopes.All, the list the token handler checks
// with AgentScopes.IsKnown), and the page and document links. ScopePurposes must name every scope
// in AgentScopes.All; a scope without a purpose fails the render, so a new scope cannot ship
// undocumented. The readiness drift test checks every route and scope the served text names
// against the running host.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class TimeWarpIdentitySkill
{
  public const string Name = "timewarp-identity";
  public const string Path = "/.well-known/agent-skills/" + Name + "/SKILL.md";

  public static string Description(string productName) =>
    "Register an " + AgentKeySkillProtocol.Algorithm + " agent public key and issue short-lived scoped opaque bearer tokens on a "
    + productName + " host. Use when onboarding a machine agent without a browser or human sponsor.";

  public static string Render(string productName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(productName);
    var startRegisterContractRoute = ContractRoute.Of(typeof(Features.Identity.StartAgentKeyRegistration.Command));
    var completeRegisterContractRoute = ContractRoute.Of(typeof(Features.Identity.CompleteAgentKeyRegistration.Command));
    var startTokenContractRoute = ContractRoute.Of(typeof(Features.Identity.StartAgentTokenIssuance.Command));
    var completeTokenContractRoute = ContractRoute.Of(typeof(Features.Identity.CompleteAgentTokenIssuance.Command));
    var whoAmIContractRoute = ContractRoute.Of(typeof(Features.Identity.GetAgentIdentity.Query));
    var requestLinkContractRoute = ContractRoute.Of(typeof(Features.AgentLinks.RequestAgentHumanLink.Command));
    var humanUxContractRoute = ContractRoute.Of(typeof(Features.AgentLinks.GetHumanUx.Query));

    StringBuilder stringBuilder = new();
    stringBuilder.Append(AgentSkills.FrontMatter(Name, Description(productName)));
    stringBuilder.Append("# TimeWarp.Identity — agent onboarding on ").Append(productName).Append("\n\n");
    stringBuilder.Append("This host is **passkey / agent-key first**. Agents do not use email/password.\n");
    stringBuilder.Append(AgentKeySkillProtocol.KeyFormatMarkdown).Append('\n');
    stringBuilder.Append("Full auth story: ").Append(Link(AgentDiscoveryLinks.AuthPath))
      .Append(". Discovery index: ").Append(Link(AgentDiscoveryLinks.LlmsPath)).Append(".\n");
    stringBuilder.Append("Browser WebMCP tools are a separate transport from the MCP card: ").Append(Link(AgentDiscoveryLinks.LlmsPath))
      .Append(" and ").Append(Link(WebMcpDiscoveryCatalog.DocumentPath)).Append(".\n\n");

    stringBuilder.Append("## Ceremony (no browser)\n\n");
    stringBuilder.Append("| Step | Method | Route | Body → response |\n");
    stringBuilder.Append("|------|--------|-------|-----------------|\n");
    CeremonyRow(stringBuilder, "Start register", startRegisterContractRoute, "→ one-time `challenge`");
    CeremonyRow(stringBuilder, "Complete register", completeRegisterContractRoute, "`publicKey`, `challenge`, `signature`, optional `nickname` → `principalId`, `keyId`");
    CeremonyRow(stringBuilder, "Start token", startTokenContractRoute, "→ fresh `challenge`");
    CeremonyRow(stringBuilder, "Complete token", completeTokenContractRoute, "`keyId`, `challenge`, `signature`, `scopes` → bearer + expiry");
    CeremonyRow(stringBuilder, "Who am I", whoAmIContractRoute, "Headers `Authorization: Bearer <token>` and `DPoP`, scope `" + AgentScopes.IdentityRead + "`");
    stringBuilder.Append('\n');

    stringBuilder.Append("## Proof-of-possession domains\n\n").Append(AgentKeySkillProtocol.ProofDomainsMarkdown).Append('\n');

    stringBuilder.Append("## Known scopes (v1)\n\n");
    stringBuilder.Append("| Scope | Purpose |\n");
    stringBuilder.Append("|-------|---------|\n");
    foreach (string scope in AgentScopes.All)
    {
      stringBuilder.Append("| `").Append(scope).Append("` | ").Append(ScopePurpose(scope)).Append(" |\n");
    }

    stringBuilder.Append('\n').Append(AgentKeySkillProtocol.TokenRulesMarkdown).Append('\n');

    stringBuilder.Append("## Your key stays yours\n\n").Append(AgentKeySkillProtocol.KeyCustodyMarkdown).Append('\n');

    stringBuilder.Append(AgentKeySkillProtocol.ClientsMarkdown(whoAmIContractRoute.Path)).Append('\n');

    stringBuilder.Append("## Revocation\n\n");
    stringBuilder.Append("A token stops working as soon as the key that issued it is revoked, not only at expiry: the next call gets **401**. ")
      .Append("Revoking one of your own keys (`").Append(AgentScopes.CredentialManage)
      .Append("`) does that, and so can a human you linked to.\n\n");
    stringBuilder.Append("If you requested a link to a human (").Append(requestLinkContractRoute.MethodAndPath)
      .Append(") and they approved it, that human can revoke the link from their Agent links page. After that ")
      .Append(humanUxContractRoute.MethodAndPath)
      .Append(" returns **409**; request the link again if you need it. When you have no other approved human, that person can ")
      .Append("also revoke **all** of your keys. Your tokens then get **401** and you must register a new key. Details: ")
      .Append(Link(AgentDiscoveryLinks.AuthPath)).Append(", section *Optional human link*.\n\n");

    stringBuilder.Append("## Humans (browser)\n\n");
    stringBuilder.Append("WebAuthn passkeys: UI at ").Append(Link(Features.Identity.PasskeysPage.GetPageUrl()))
      .Append(" and ").Append(Link(Features.Identity.LoginPage.GetPageUrl())).Append("; ceremony at ");
    stringBuilder.AppendJoin
    (
      ", ",
      new[]
      {
        ContractRoute.Of(typeof(Features.Identity.StartPasskeyRegistration.Command)),
        ContractRoute.Of(typeof(Features.Identity.CompletePasskeyRegistration.Command)),
        ContractRoute.Of(typeof(Features.Identity.StartPasskeyAuthentication.Command)),
        ContractRoute.Of(typeof(Features.Identity.CompletePasskeyAuthentication.Command)),
      }.Select(static contractRoute => contractRoute.MethodAndPath)
    );
    stringBuilder.Append(". Session cookie after complete.\n\n");

    stringBuilder.Append("## Payment\n\n");
    stringBuilder.Append("Identity answers *who*. **x402** (TimeWarp.402) answers *did they pay* on paid routes only. ")
      .Append("Free and discovery routes **never** return HTTP **402**.\n");
    return stringBuilder.ToString();
  }

  private static string ScopePurpose(string scope) => scope switch
  {
    AgentScopes.IdentityRead => ContractRoute.Of(typeof(Features.Identity.GetAgentIdentity.Query)).Code + " and similar reads",
    AgentScopes.CredentialManage => "List, add, and revoke own credentials ("
      + ContractRoute.Of(typeof(Features.Identity.GetCredentials.Query)).MethodAndPath + ", "
      + ContractRoute.Of(typeof(Features.Identity.AddAgentKey.Command)).MethodAndPath + ", "
      + ContractRoute.Of(typeof(Features.Identity.RevokeCredential.Command)).MethodAndPath + ")",
    AgentScopes.DemoInvoke => ContractRoute.Of(typeof(Features.MeteredCapability.InvokeMeteredCapability.Query)).MethodAndPath
      + " (credit or x402)",
    AgentScopes.FeedbackRead => "Read feedback filings",
    AgentScopes.FeedbackNote => "Add a triage note to a feedback filing",
    AgentScopes.FeedbackSeverity => "Set a feedback filing's severity",
    AgentScopes.FeedbackStatus => "Set a feedback filing's status",
    _ => throw new InvalidOperationException("Agent scope " + scope + " has no purpose in the timewarp-identity skill."),
  };

  private static void CeremonyRow(StringBuilder stringBuilder, string step, ContractRoute contractRoute, string body) =>
    stringBuilder.Append("| ").Append(step).Append(" | `").Append(contractRoute.Method).Append("` | `").Append(contractRoute.Path)
      .Append("` | ").Append(body).Append(" |\n");

  private static string Link(string path) => "[" + path + "](" + path + ")";
}
