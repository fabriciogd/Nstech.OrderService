using FluentValidation.TestHelper;
using OrderService.Application.Features.V1.Orders.PlaceOrder;

namespace OrderService.Application.Tests.Features.V1.Orders.PlaceOrder;

public sealed class PlaceOrderCommandValidatorTests
{
    private readonly PlaceOrderCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_Passes() =>
        _validator.TestValidate(new PlaceOrderCommand(null, [new(Guid.NewGuid(), 1)])).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Validate_NullItems_Fails() =>
        _validator.TestValidate(new PlaceOrderCommand(null, null)).ShouldHaveValidationErrorFor(c => c.Items);

    [Fact]
    public void Validate_EmptyItems_Fails() =>
        _validator.TestValidate(new PlaceOrderCommand(null, [])).ShouldHaveValidationErrorFor(c => c.Items);

    [Fact]
    public void Validate_TooManyItems_Fails()
    {
        var items = Enumerable.Range(0, PlaceOrderCommandValidator.MaxItems + 1)
            .Select(_ => new PlaceOrderItem(Guid.NewGuid(), 1))
            .ToList();

        _validator.TestValidate(new PlaceOrderCommand(null, items)).ShouldHaveValidationErrorFor(c => c.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_InvalidQuantity_Fails(int quantity) =>
        _validator.TestValidate(new PlaceOrderCommand(null, [new(Guid.NewGuid(), quantity)]))
            .ShouldHaveValidationErrorFor("Items[0].Quantity");

    [Fact]
    public void Validate_EmptyProductId_Fails() =>
        _validator.TestValidate(new PlaceOrderCommand(null, [new(Guid.Empty, 1)]))
            .ShouldHaveValidationErrorFor("Items[0].ProductId");
}
