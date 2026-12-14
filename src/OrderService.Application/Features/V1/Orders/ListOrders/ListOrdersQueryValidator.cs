using FluentValidation;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Orders.ListOrders;

public sealed class ListOrdersQueryValidator : AbstractValidator<ListOrdersQuery>
{
    public ListOrdersQueryValidator()
    {
        RuleFor(query => query.Page)
            .InclusiveBetween(1, ListOrdersQuery.MaxPage)
            .WithMessage(string.Format(Message.InvalidPage, ListOrdersQuery.MaxPage));

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListOrdersQuery.MaxPageSize)
            .WithMessage(string.Format(Message.InvalidPageSize, ListOrdersQuery.MaxPageSize));

        RuleFor(query => query.Status)
            .IsInEnum().WithMessage(Message.OrderStatusInvalid);

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From!.Value)
            .When(query => query.From.HasValue && query.To.HasValue)
            .WithMessage(Message.InvalidDateRange);
    }
}
