using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.Entities;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Customer = Guid.NewGuid();
    private static readonly Guid Keyboard = Guid.NewGuid();
    private static readonly Guid Mouse = Guid.NewGuid();

    [Fact]
    public void Place_ValidLines_StartsPlacedWithTotal()
    {
        var order = Place(Line(Keyboard, 349.90m, 2), Line(Mouse, 50m, 1));

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(Customer, order.CustomerId);
        Assert.Equal(749.80m, order.Total.Amount);
        Assert.Equal("BRL", order.Total.Currency.Code);
        Assert.Equal(Now, order.CreatedAt);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public void Place_NoLines_Throws() => Assert.Throws<DomainException>(() => Place());

    [Fact]
    public void Place_EmptyIds_Throws()
    {
        Assert.Throws<DomainException>(() => Order.Place(Guid.Empty, Customer, [Line(Keyboard, 10m, 1)], Guid.NewGuid, Now));
        Assert.Throws<DomainException>(() => Order.Place(Guid.NewGuid(), Guid.Empty, [Line(Keyboard, 10m, 1)], Guid.NewGuid, Now));
    }

    [Fact]
    public void Place_SameProductTwice_SumsQuantities()
    {
        var order = Place(Line(Keyboard, 10m, 2), Line(Keyboard, 10m, 3));

        var item = Assert.Single(order.Items);
        Assert.Equal(5, item.Quantity.Value);
        Assert.Equal(50m, order.Total.Amount);
    }

    [Fact]
    public void Place_SameProductWithDifferentPrices_Throws() =>
        Assert.Throws<DomainException>(() => Place(Line(Keyboard, 10m, 1), Line(Keyboard, 11m, 1)));

    [Fact]
    public void Place_QuantityOverflow_Throws() =>
        Assert.Throws<DomainException>(() => Place(Line(Keyboard, 1m, int.MaxValue), Line(Keyboard, 1m, 1)));

    [Fact]
    public void Place_MixedCurrencies_Throws() =>
        Assert.Throws<DomainException>(() => Place(Line(Keyboard, 10m, 1), Line(Mouse, 10m, 1, "USD")));

    [Fact]
    public void Place_ItemKeepsPriceSnapshot()
    {
        var order = Place(Line(Keyboard, 12.50m, 4));

        var item = Assert.Single(order.Items);
        Assert.Equal(12.50m, item.UnitPrice.Amount);
        Assert.Equal(50m, item.Subtotal.Amount);
    }

    [Fact]
    public void Confirm_PlacedOrder_BecomesConfirmed()
    {
        var order = Place(Line(Keyboard, 10m, 1));

        Assert.True(order.Confirm());
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void Confirm_AlreadyConfirmed_IsNoOp()
    {
        var order = Place(Line(Keyboard, 10m, 1));
        order.Confirm();

        Assert.False(order.Confirm());
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void Confirm_CanceledOrder_Throws()
    {
        var order = Place(Line(Keyboard, 10m, 1));
        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(order, OrderStatus.Canceled);

        Assert.Throws<DomainException>(() => order.Confirm());
        Assert.Equal(OrderStatus.Canceled, order.Status);
    }

    [Fact]
    public void Cancel_PlacedOrder_BecomesCanceled()
    {
        var order = Place(Line(Keyboard, 10m, 1));

        Assert.True(order.Cancel());
        Assert.Equal(OrderStatus.Canceled, order.Status);
    }

    [Fact]
    public void Cancel_ConfirmedOrder_BecomesCanceled()
    {
        var order = Place(Line(Keyboard, 10m, 1));
        order.Confirm();

        Assert.True(order.Cancel());
        Assert.Equal(OrderStatus.Canceled, order.Status);
    }

    [Fact]
    public void Cancel_AlreadyCanceled_IsNoOp()
    {
        var order = Place(Line(Keyboard, 10m, 1));
        order.Cancel();

        Assert.False(order.Cancel());
        Assert.Equal(OrderStatus.Canceled, order.Status);
    }

    private static Order Place(params OrderLine[] lines) =>
        Order.Place(Guid.NewGuid(), Customer, lines, Guid.NewGuid, Now);

    private static OrderLine Line(Guid productId, decimal price, int quantity, string currency = "BRL") =>
        new(productId, Money.Create(price, Currency.Create(currency)), Quantity.Create(quantity));
}
