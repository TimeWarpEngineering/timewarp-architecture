#region Purpose
// Round-trip tests for the identity feature contract GetCredentials_Response: the wire shape where serialization can actually diverge.
#endregion

#region Design
// Never_Serializes_Handle_Or_PublicMaterial is the contract-level half of a
// two-layer pin — a reflection-based structural assertion (CredentialSummary has no
// Handle/PublicMaterial property, so a Label containing "handle" cannot false-fail it) plus a
// wire-level json.ShouldNotContain as belt-and-suspenders, proving the promise survives actual
// JSON serialization, not just the C# type shape. The integration-level twin
// (Credential_List_Tests.cs's Never_Serializes_Handle_Or_PublicMaterial) proves the same
// two-layer promise survives the whole generated-endpoint pipeline too.
// Never_Serializes_Handle_Or_PublicMaterial: Structural check FIRST — the real guarantee, and the only one that cannot false-fail on Label content: CredentialSummary itself has no Handle/PublicMaterial member.
#endregion

namespace IdentityContracts_;

internal class GetCredentials_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetCredentials_Response_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    var firstCredentialId = CredentialId.New();
    GetCredentials.Response response = new
    (
      [
        new GetCredentials.CredentialSummary
        (
          firstCredentialId, CredentialType.Passkey, "1Password", "Work laptop",
          DateTimeOffset.UtcNow.AddDays(-10), revokedAt: null, isActive: true,
          new RegisteredWith(AuthenticatorAttachment.Platform, "Chrome", "Windows"), "3f9a1c2e",
          lastUsedAt: new DateTimeOffset(2026, 9, 23, 8, 30, 0, TimeSpan.Zero),
          canRevoke: true,
          canRename: true
        ),
        new GetCredentials.CredentialSummary
        (
          CredentialId.New(), CredentialType.AgentKey, label: null, nickname: null,
          DateTimeOffset.UtcNow.AddDays(-5), revokedAt: DateTimeOffset.UtcNow, isActive: false,
          RegisteredWith.UnknownRegisteredWith, "b71e04dd"
        ),
        new GetCredentials.CredentialSummary
        (
          CredentialId.New(), CredentialType.EntraAccount, "Microsoft 365", nickname: null,
          DateTimeOffset.UtcNow.AddDays(-2), revokedAt: null, isActive: true,
          RegisteredWith.UnknownRegisteredWith, "5c7d9e01",
          accountHint: "steve@contoso.com",
          canRevoke: false,
          canRename: true
        )
      ],
      canLinkMicrosoft365: true,
      canAddPasskey: true
    );

    GetCredentials.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.Credentials.Count.ShouldBe(3);
    parsedResponse.Credentials[0].CredentialId.ShouldBe(response.Credentials[0].CredentialId);
    parsedResponse.Credentials[0].CredentialType.ShouldBe(CredentialType.Passkey);
    parsedResponse.Credentials[0].Label.ShouldBe("1Password");
    parsedResponse.Credentials[0].Nickname.ShouldBe("Work laptop");
    parsedResponse.Credentials[0].IsActive.ShouldBeTrue();
    parsedResponse.Credentials[0].RevokedAt.ShouldBeNull();
    parsedResponse.Credentials[0].RegisteredWith.ShouldBe(new RegisteredWith(AuthenticatorAttachment.Platform, "Chrome", "Windows"));
    parsedResponse.Credentials[0].Fingerprint.ShouldBe("3f9a1c2e");
    parsedResponse.Credentials[0].LastUsedAt.ShouldBe(new DateTimeOffset(2026, 9, 23, 8, 30, 0, TimeSpan.Zero));
    parsedResponse.Credentials[1].Label.ShouldBeNull();
    parsedResponse.Credentials[1].Nickname.ShouldBeNull();
    parsedResponse.Credentials[1].IsActive.ShouldBeFalse();
    parsedResponse.Credentials[1].RevokedAt.ShouldNotBeNull();
    parsedResponse.Credentials[1].RegisteredWith.IsUnknown.ShouldBeTrue();
    parsedResponse.Credentials[1].Fingerprint.ShouldBe("b71e04dd");
    parsedResponse.Credentials[1].LastUsedAt.ShouldBeNull("never-used rides the wire as an explicit null (task 248-002)");
    parsedResponse.Credentials[0].AccountHint.ShouldBeNull("passkeys carry no external account (task 250)");
    parsedResponse.Credentials[2].CredentialType.ShouldBe(CredentialType.EntraAccount);
    parsedResponse.Credentials[2].Label.ShouldBe("Microsoft 365");
    parsedResponse.Credentials[2].AccountHint.ShouldBe("steve@contoso.com");
    parsedResponse.Credentials[0].CanRevoke.ShouldBeTrue();
    parsedResponse.Credentials[0].CanRename.ShouldBeTrue();
    parsedResponse.Credentials[1].CanRevoke.ShouldBeFalse("a revoked row gets no flags");
    parsedResponse.Credentials[1].CanRename.ShouldBeFalse();
    parsedResponse.Credentials[2].CanRevoke.ShouldBeFalse();
    parsedResponse.Credentials[2].CanRename.ShouldBeTrue();
    parsedResponse.CanLinkMicrosoft365.ShouldBeTrue();
    parsedResponse.CanAddPasskey.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task SerializeAndDeserialize_Mock_Response_With_Flags()
  {
    GetCredentials.Response response = GetCredentials.GetMockResponseFactory()(new GetCredentials.Query());

    GetCredentials.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.Credentials.Count.ShouldBe(response.Credentials.Count);
    for (int index = 0; index < response.Credentials.Count; index++)
    {
      parsedResponse.Credentials[index].CanRevoke.ShouldBe(response.Credentials[index].CanRevoke, $"row {index} CanRevoke");
      parsedResponse.Credentials[index].CanRename.ShouldBe(response.Credentials[index].CanRename, $"row {index} CanRename");
    }

    parsedResponse.CanLinkMicrosoft365.ShouldBe(response.CanLinkMicrosoft365);
    parsedResponse.CanAddPasskey.ShouldBe(response.CanAddPasskey);

    string json = JsonSerializer.Serialize(response, ContractSerialization.JsonSerializerOptions);
    json.ShouldContain("\"canRevoke\":true");
    json.ShouldContain("\"canRename\":true");
    json.ShouldContain("\"canLinkMicrosoft365\":false");
    json.ShouldContain("\"canAddPasskey\":true");
    return Task.CompletedTask;
  }

  public static Task Default_Missing_Flags_To_False()
  {
    GetCredentials.Response fullResponse = GetCredentials.GetMockResponseFactory()(new GetCredentials.Query());
    JsonObject rootJsonObject = JsonSerializer.SerializeToNode(fullResponse, ContractSerialization.JsonSerializerOptions)!.AsObject();
    rootJsonObject.Remove("canLinkMicrosoft365");
    rootJsonObject.Remove("canAddPasskey");
    foreach (JsonNode? rowJsonNode in rootJsonObject["credentials"]!.AsArray())
    {
      rowJsonNode!.AsObject().Remove("canRevoke");
      rowJsonNode.AsObject().Remove("canRename");
    }

    string json = rootJsonObject.ToJsonString();
    json.ShouldNotContain("canRevoke");

    GetCredentials.Response parsedResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(json, ContractSerialization.JsonSerializerOptions).ShouldNotBeNull();

    parsedResponse.Credentials.Count.ShouldBe(fullResponse.Credentials.Count);
    parsedResponse.Credentials.ShouldAllBe(static credentialSummary => !credentialSummary.CanRevoke && !credentialSummary.CanRename);
    parsedResponse.CanLinkMicrosoft365.ShouldBeFalse();
    parsedResponse.CanAddPasskey.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Never_Serializes_Handle_Or_PublicMaterial()
  {
    string[] propertyNames = typeof(GetCredentials.CredentialSummary).GetProperties().Select(propertyInfo => propertyInfo.Name).ToArray();
    propertyNames.ShouldNotContain(nameof(Credential.Handle));
    propertyNames.ShouldNotContain(nameof(Credential.PublicMaterial));

    GetCredentials.Response response = new
    (
      [
        new GetCredentials.CredentialSummary
        (
          CredentialId.New(), CredentialType.Passkey, "laptop", nickname: null, DateTimeOffset.UtcNow,
          revokedAt: null, isActive: true, RegisteredWith.UnknownRegisteredWith, "0123abcd"
        )
      ]
    );

    string json = JsonSerializer.Serialize(response, ContractSerialization.JsonSerializerOptions);

    json.ToLowerInvariant().ShouldNotContain("handle");
    json.ToLowerInvariant().ShouldNotContain("publicmaterial");
    json.ShouldContain("\"fingerprint\":\"0123abcd\"");
    return Task.CompletedTask;
  }
}
