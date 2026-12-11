using MediatR;

namespace OrderService.Application.Features.V1.Products.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IRequest<ProductResponse>;
