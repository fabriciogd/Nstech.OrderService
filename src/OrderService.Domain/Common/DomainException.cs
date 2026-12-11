namespace OrderService.Domain.Common;

/// <summary>Violação de uma regra de negócio.</summary>
public class DomainException(string message) : Exception(message);
