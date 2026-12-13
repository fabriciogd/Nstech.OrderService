namespace OrderService.Domain.Enums;

/// <summary>Estados do pedido. Nasce <see cref="Placed"/>; confirmar baixa o estoque; cancelar chega em fase seguinte.</summary>
public enum OrderStatus
{
    Placed,
    Confirmed,
    Canceled
}
