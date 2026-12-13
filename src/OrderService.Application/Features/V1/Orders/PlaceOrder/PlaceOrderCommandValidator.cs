using FluentValidation;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Orders.PlaceOrder;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public const int MaxItems = 100;

    public PlaceOrderCommandValidator()
    {
        RuleFor(command => command.Items)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(Message.OrderItemsRequired)
            .Must(items => items!.Count <= MaxItems).WithMessage(string.Format(Message.OrderItemsTooMany, MaxItems));

        RuleForEach(command => command.Items).ChildRules(item =>
        {
            item.RuleFor(line => line.ProductId).NotEmpty().WithMessage(Message.ProductIdRequired);
            item.RuleFor(line => line.Quantity).GreaterThan(0).WithMessage(Message.InvalidQuantity);
        });
    }
}
