using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Products;
using OrderService.Application.Features.V1.Products.GetProductById;
using OrderService.Domain.Resources;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Queries.Mappings;

namespace OrderService.Infrastructure.Data.Queries.V1.Products;

internal sealed class GetProductByIdQueryHandler(AppDbContext context)
    : IRequestHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<ProductResponse> Handle(GetProductByIdQuery request, CancellationToken cancellationToken) =>
        await context.Products
            .AsNoTracking()
            .Where(product => product.Id == request.Id)
            .ProjectToResponse(context.Stocks.AsNoTracking())
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException(
            string.Format(CultureInfo.InvariantCulture, Message.ProductNotFound, request.Id));
}
