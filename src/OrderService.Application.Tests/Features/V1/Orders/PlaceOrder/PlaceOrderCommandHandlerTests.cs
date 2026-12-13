using FluentValidation;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.PlaceOrder;
using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Tests.Features.V1.Orders.PlaceOrder;

public sealed class PlaceOrderCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IStockRepository _stocks = Substitute.For<IStockRepository>();
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Product _keyboard = CreateProduct("KEY", 100m);

    public PlaceOrderCommandHandlerTests()
    {
        _user.CustomerId.Returns(_customerId);
        _customers.ExistsAsync(_customerId, Arg.Any<CancellationToken>()).Returns(true);
        _products.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => ((IReadOnlyCollection<Guid>)call[0]).Where(id => id == _keyboard.Id).Select(_ => _keyboard).ToList());
        WithStock(10);
    }

    [Fact]
    public async Task Handle_ValidOrder_SavesPlacedOrderWithTotal()
    {
        var response = await HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 2), new(_keyboard.Id, 1)]));

        Assert.Equal("Placed", response.Status);
        Assert.Equal(_customerId, response.CustomerId);
        Assert.Equal(300m, response.Total);
        Assert.Equal(new OrderItemResponse(_keyboard.Id, 3, 100m, 300m), Assert.Single(response.Items));
        _orders.Received(1).Add(Arg.Is<Order>(order => order.Id == response.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CustomerRole_IgnoresCustomerIdFromBody()
    {
        var response = await HandleAsync(new PlaceOrderCommand(Guid.NewGuid(), [new(_keyboard.Id, 1)]));

        Assert.Equal(_customerId, response.CustomerId);
    }

    [Fact]
    public async Task Handle_AdminWithoutCustomerId_ThrowsValidation()
    {
        _user.IsAdmin.Returns(true);

        await Assert.ThrowsAsync<ValidationException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 1)])));
    }

    [Fact]
    public async Task Handle_AdminWithCustomerId_OrdersForThatCustomer()
    {
        var other = Guid.NewGuid();
        _user.IsAdmin.Returns(true);
        _customers.ExistsAsync(other, Arg.Any<CancellationToken>()).Returns(true);

        var response = await HandleAsync(new PlaceOrderCommand(other, [new(_keyboard.Id, 1)]));

        Assert.Equal(other, response.CustomerId);
    }

    [Fact]
    public async Task Handle_UserWithoutCustomer_ThrowsValidation()
    {
        _user.CustomerId.Returns((Guid?)null);

        await Assert.ThrowsAsync<ValidationException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 1)])));
    }

    [Fact]
    public async Task Handle_UnknownCustomer_ThrowsNotFound()
    {
        _customers.ExistsAsync(_customerId, Arg.Any<CancellationToken>()).Returns(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 1)])));
    }

    [Fact]
    public async Task Handle_UnknownProduct_ThrowsNotFoundWithoutSaving()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(Guid.NewGuid(), 1)])));

        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_InactiveProduct_ThrowsDomainException()
    {
        var inactive = CreateProduct("OLD", 10m, isActive: false);
        _products.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([inactive]);

        await Assert.ThrowsAsync<DomainException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(inactive.Id, 1)])));
    }

    [Fact]
    public async Task Handle_QuantityAboveStock_ThrowsInsufficientStock()
    {
        WithStock(4);

        var exception = await Assert.ThrowsAsync<InsufficientStockException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 3), new(_keyboard.Id, 2)])));

        Assert.Equal(5, exception.Requested);
        Assert.Equal(4, exception.Available);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_ProductWithoutStockRow_CountsAsZero()
    {
        _stocks.GetByProductIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);

        await Assert.ThrowsAsync<InsufficientStockException>(
            () => HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 1)])));
    }

    [Fact]
    public async Task Handle_ValidOrder_DoesNotDecreaseStock()
    {
        var stock = WithStock(10);

        await HandleAsync(new PlaceOrderCommand(null, [new(_keyboard.Id, 4)]));

        Assert.Equal(10, stock.AvailableQuantity);
    }

    private Stock WithStock(int quantity)
    {
        var stock = Stock.Create(_keyboard.Id, quantity, Now);
        _stocks.GetByProductIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([stock]);

        return stock;
    }

    private Task<OrderResponse> HandleAsync(PlaceOrderCommand command) =>
        new PlaceOrderCommandHandler(
            _user, _customers, _products, _stocks, _orders, _unitOfWork,
            new FakeTimeProvider(Now), new FakeLogger<PlaceOrderCommandHandler>())
            .Handle(command, CancellationToken.None);

    private static Product CreateProduct(string sku, decimal price, bool isActive = true) =>
        Product.Create(Guid.NewGuid(), sku, sku, Money.Create(price, Currency.Create("BRL")), Now, isActive);
}
