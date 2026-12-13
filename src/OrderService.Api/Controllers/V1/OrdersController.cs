using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.CancelOrder;
using OrderService.Application.Features.V1.Orders.ConfirmOrder;
using OrderService.Application.Features.V1.Orders.GetOrderById;
using OrderService.Application.Features.V1.Orders.ListOrders;
using OrderService.Application.Features.V1.Orders.PlaceOrder;

namespace OrderService.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/orders")]
public sealed class OrdersController(ISender sender) : ControllerBase
{
    /// <summary>Cria um pedido em estado Placed; o estoque é validado, mas só baixa na confirmação.</summary>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Place(
        [FromBody] PlaceOrderCommand command,
        CancellationToken cancellationToken)
    {
        var order = await sender.Send(command, cancellationToken);

        return Created($"/v1/orders/{order.Id}", order);
    }

    /// <summary>
    /// Lista pedidos, do mais recente ao mais antigo. Cliente vê só os próprios; administrador pode filtrar por cliente.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<OrderSummaryResponse>>> List(
        [FromQuery] ListOrdersQuery query,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(query, cancellationToken));

    /// <summary>Retorna um pedido com seus itens. Pedido de outro cliente responde 404.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetOrderByIdQuery(id), cancellationToken));

    /// <summary>
    /// Confirma o pedido e baixa o estoque dos itens. Repetir a chamada não baixa de novo; pedido cancelado ou sem
    /// estoque suficiente responde 409.
    /// </summary>
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Confirm(Guid id, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ConfirmOrderCommand(id), cancellationToken));

    /// <summary>
    /// Cancela o pedido; se estava confirmado, devolve o estoque dos itens. Repetir a chamada não devolve de novo.
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new CancelOrderCommand(id), cancellationToken));
}
