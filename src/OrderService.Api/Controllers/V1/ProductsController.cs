using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Application.Features.V1.Products.GetProductById;
using OrderService.Application.Features.V1.Products.ListProducts;

namespace OrderService.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/products")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    /// <summary>Lista o catálogo, paginado e ordenado por nome.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<ProductResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> List(
        [FromQuery] ListProductsQuery query,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(query, cancellationToken));

    /// <summary>Retorna um produto pelo identificador.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetProductByIdQuery(id), cancellationToken));
}
