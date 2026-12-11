using FluentValidation;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Products.ListProducts;

public sealed class ListProductsQueryValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsQueryValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1).WithMessage(Message.InvalidPage);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListProductsQuery.MaxPageSize)
            .WithMessage(string.Format(Message.InvalidPageSize, ListProductsQuery.MaxPageSize));
    }
}
