namespace OrderService.Application.Exceptions;

/// <summary>O recurso pedido não existe.</summary>
public sealed class NotFoundException(string message) : Exception(message);
