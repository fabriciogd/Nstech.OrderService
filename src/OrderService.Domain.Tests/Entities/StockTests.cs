using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Tests.Entities;

public class StockTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));
    private static readonly DateTimeOffset Later = Now.AddMinutes(5);

    private static Stock NewStock(int quantity = 10) => Stock.Create(Guid.NewGuid(), quantity, Now);

    [Fact]
    public void Create_ValidData_StoresQuantityAndUtc()
    {
        var productId = Guid.NewGuid();

        var stock = Stock.Create(productId, 7, Now);

        Assert.Equal(productId, stock.ProductId);
        Assert.Equal(7, stock.AvailableQuantity);
        Assert.Equal(Now, stock.UpdatedAt);
        Assert.Equal(TimeSpan.Zero, stock.UpdatedAt.Offset);
    }

    [Fact]
    public void Create_ZeroQuantity_IsAllowed() =>
        Assert.Equal(0, Stock.Create(Guid.NewGuid(), 0, Now).AvailableQuantity);

    [Fact]
    public void Create_EmptyProductId_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => Stock.Create(Guid.Empty, 1, Now));

        Assert.Equal(Message.ProductIdRequired, exception.Message);
    }

    [Fact]
    public void Create_NegativeQuantity_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => Stock.Create(Guid.NewGuid(), -1, Now));

        Assert.Equal(Message.StockQuantityNegative, exception.Message);
    }

    [Fact]
    public void Decrease_EnoughStock_ReducesQuantityAndUpdatesTimestamp()
    {
        var stock = NewStock(10);

        stock.Decrease(4, Later);

        Assert.Equal(6, stock.AvailableQuantity);
        Assert.Equal(Later, stock.UpdatedAt);
    }

    [Fact]
    public void Decrease_ExactQuantity_LeavesZero()
    {
        var stock = NewStock(5);

        stock.Decrease(5, Later);

        Assert.Equal(0, stock.AvailableQuantity);
    }

    [Fact]
    public void Decrease_MoreThanAvailable_ThrowsAndKeepsState()
    {
        var stock = NewStock(3);

        var exception = Assert.Throws<InsufficientStockException>(() => stock.Decrease(4, Later));

        Assert.Equal(stock.ProductId, exception.ProductId);
        Assert.Equal(4, exception.Requested);
        Assert.Equal(3, exception.Available);
        Assert.Equal(string.Format(Message.InsufficientStock, stock.ProductId, 4, 3), exception.Message);
        Assert.Equal(3, stock.AvailableQuantity);
        Assert.Equal(Now, stock.UpdatedAt);
    }

    [Fact]
    public void Decrease_EmptyStock_Throws() =>
        Assert.Throws<InsufficientStockException>(() => NewStock(0).Decrease(1, Later));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Decrease_NonPositiveQuantity_Throws(int quantity)
    {
        var stock = NewStock();

        var exception = Assert.Throws<DomainException>(() => stock.Decrease(quantity, Later));

        Assert.Equal(Message.InvalidQuantity, exception.Message);
        Assert.Equal(10, stock.AvailableQuantity);
    }

    [Fact]
    public void Increase_PositiveQuantity_AddsAndUpdatesTimestamp()
    {
        var stock = NewStock(2);

        stock.Increase(3, Later);

        Assert.Equal(5, stock.AvailableQuantity);
        Assert.Equal(Later, stock.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Increase_NonPositiveQuantity_Throws(int quantity)
    {
        var stock = NewStock();

        var exception = Assert.Throws<DomainException>(() => stock.Increase(quantity, Later));

        Assert.Equal(Message.InvalidQuantity, exception.Message);
        Assert.Equal(10, stock.AvailableQuantity);
    }

    [Fact]
    public void Increase_BeyondIntLimit_ThrowsAndKeepsState()
    {
        var stock = NewStock(int.MaxValue);

        var exception = Assert.Throws<DomainException>(() => stock.Increase(1, Later));

        Assert.Equal(Message.StockQuantityOverflow, exception.Message);
        Assert.Equal(int.MaxValue, stock.AvailableQuantity);
    }

    [Fact]
    public void DecreaseThenIncrease_SameQuantity_RestoresBalance()
    {
        var stock = NewStock(10);

        stock.Decrease(6, Later);
        stock.Increase(6, Later);

        Assert.Equal(10, stock.AvailableQuantity);
    }
}
