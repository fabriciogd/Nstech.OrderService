namespace OrderService.Application.Abstractions;

/// <summary>
/// Marca o command que lê e grava o mesmo estado: se outra requisição alterar esse estado no meio,
/// o command é reexecutado do início (ADR-020). O handler deve poder ser reexecutado sem efeito colateral
/// antes da gravação.
/// </summary>
public interface IRetryOnConcurrencyConflict;
