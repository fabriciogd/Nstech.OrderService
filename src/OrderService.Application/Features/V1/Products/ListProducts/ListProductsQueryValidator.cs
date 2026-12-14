using FluentValidation;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Products.ListProducts;

public sealed class ListProductsQueryValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsQueryValidator()
    {
        RuleFor(query => query.Page)
            .InclusiveBetween(1, ListProductsQuery.MaxPage)
            .WithMessage(string.Format(Message.InvalidPage, ListProductsQuery.MaxPage));

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, ListProductsQuery.MaxPageSize)
            .WithMessage(string.Format(Message.InvalidPageSize, ListProductsQuery.MaxPageSize));
    }
}
