using OrderService.Domain.Common;
using Texts = OrderService.Domain.Resources.Message;

namespace OrderService.Application.Exceptions;

/// <summary>O estado foi alterado por outra requisição durante a gravação. Responde 409 como qualquer <see cref="DomainException"/>.</summary>
public sealed class ConcurrencyConflictException() : DomainException(Texts.ConcurrencyConflict);
