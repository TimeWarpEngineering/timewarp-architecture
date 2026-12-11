#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;IDE0161;IDE0058;IDE0211

#region Purpose
// Host-free checks of the agentic checkout contracts: JSON round-trips and the cart rules.
#endregion

#region Design
// Round-trips go through ContractSerializationDefaults, the options every contract seam uses, so
// the typed session id, the status enum (a PascalCase string), and the read-only line items
// survive serialization. CheckoutItemsValidator is checked directly for its bounds (empty cart,
// more than MaxItems entries, quantity over MaxQuantity); the HTTP 400 path is in
// agentic-checkout-tests.cs.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgenticCheckout
{

  using System.Text.Json;
  using Shouldly;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class CheckoutContracts_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CheckoutContracts_Given_>();

    public static Task Session_Response_Should_Round_Trip()
    {
      var checkoutSessionId = CheckoutSessionId.New();
      CreateCheckoutSession.Response response = new
      (
        new CheckoutSessionView
        (
          checkoutSessionId,
          CheckoutSessionStatus.Completed,
          "USD",
          [new CheckoutLineItemView("tip", "Voluntary tip", 2, 10, 20)],
          20,
          DateTimeOffset.Parse("2026-12-11T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
          "0xabc",
          0m
        )
      );

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"checkoutSessionStatus\":\"Completed\"");
      json.ShouldContain(checkoutSessionId.ToString());
      CreateCheckoutSession.Response? roundTrippedResponse = JsonSerializer.Deserialize<CreateCheckoutSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      roundTrippedResponse.ShouldNotBeNull();
      roundTrippedResponse.CheckoutSessionView.CheckoutSessionId.ShouldBe(checkoutSessionId);
      roundTrippedResponse.CheckoutSessionView.CheckoutSessionStatus.ShouldBe(CheckoutSessionStatus.Completed);
      roundTrippedResponse.CheckoutSessionView.LineItems.Single().AmountMinor.ShouldBe(20);
      roundTrippedResponse.CheckoutSessionView.PaymentTransaction.ShouldBe("0xabc");
      return Task.CompletedTask;
    }

    public static Task Create_Command_Should_Round_Trip()
    {
      CreateCheckoutSession.Command command = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 3 }] };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      CreateCheckoutSession.Command? roundTrippedCommand = JsonSerializer.Deserialize<CreateCheckoutSession.Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      roundTrippedCommand.ShouldNotBeNull();
      roundTrippedCommand.Items.Single().OfferId.ShouldBe("tip");
      roundTrippedCommand.Items.Single().Quantity.ShouldBe(3);
      return Task.CompletedTask;
    }

    public static async Task Items_Validator_Should_Bound_The_Cart()
    {
      CheckoutItemsValidator checkoutItemsValidator = new();
      CreateCheckoutSession.Command emptyCommand = new() { Items = [] };
      CreateCheckoutSession.Command tooManyCommand = new() { Items = [.. Enumerable.Range(0, 11).Select(static _ => new CheckoutItem { OfferId = "tip", Quantity = 1 })] };
      CreateCheckoutSession.Command badQuantityCommand = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 101 }] };
      CreateCheckoutSession.Command goodCommand = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 100 }] };

      (await checkoutItemsValidator.ValidateAsync(emptyCommand)).IsValid.ShouldBeFalse();
      (await checkoutItemsValidator.ValidateAsync(tooManyCommand)).IsValid.ShouldBeFalse();
      (await checkoutItemsValidator.ValidateAsync(badQuantityCommand)).IsValid.ShouldBeFalse();
      (await checkoutItemsValidator.ValidateAsync(goodCommand)).IsValid.ShouldBeTrue();
    }
  }

}
