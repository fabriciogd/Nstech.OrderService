using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.ConfirmOrder;
using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Tests.Features.V1.Orders.ConfirmOrder;

public sealed class ConfirmOrderCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IStockRepository _stocks = Substitute.For<IStockRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();
    private readonly Order _order;
    private readonly Stock _stock;

    public ConfirmOrderCommandHandlerTests()
    {
        _user.CustomerId.Returns(_customerId);
        _order = Order.Place(
            Guid.NewGuid(),
            _customerId,
            [new OrderLine(_productId, Money.Create(100m, Currency.Create("BRL")), Quantity.Create(3))],
            Guid.NewGuid,
            Now);
        _stock = Stock.Create(_productId, 10, Now);
        _orders.GetByIdAsync(_order.Id, Arg.Any<CancellationToken>()).Returns(_order);
        _stocks.GetByProductIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([_stock]);
    }

    [Fact]
    public async Task Handle_PlacedOrder_ConfirmsAndDecreasesStock()
    {
        var response = await HandleAsync();

        Assert.Equal("Confirmed", response.Status);
        Assert.Equal(7, _stock.AvailableQuantity);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AlreadyConfirmed_DoesNotDecreaseStockAgain()
    {
        await HandleAsync();

        var response = await HandleAsync();

        Assert.Equal("Confirmed", response.Status);
        Assert.Equal(7, _stock.AvailableQuantity);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InsufficientStock_ThrowsAndSavesNothing()
    {
        var low = Stock.Create(_productId, 2, Now);
        _stocks.GetByProductIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([low]);

        await Assert.ThrowsAsync<InsufficientStockException>(HandleAsync);

        Assert.Equal(2, low.AvailableQuantity);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_ProductWithoutStockRow_ThrowsInsufficientStock()
    {
        _stocks.GetByProductIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);

        await Assert.ThrowsAsync<InsufficientStockException>(HandleAsync);
    }

    [Fact]
    public async Task Handle_CanceledOrder_ThrowsDomainException()
    {
        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(_order, Domain.Enums.OrderStatus.Canceled);

        await Assert.ThrowsAsync<DomainException>(HandleAsync);

        Assert.Equal(10, _stock.AvailableQuantity);
    }

    [Fact]
    public async Task Handle_UnknownOrder_ThrowsNotFound()
    {
        _orders.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Order?)null);

        await Assert.ThrowsAsync<NotFoundException>(HandleAsync);
    }

    [Fact]
    public async Task Handle_OrderOfAnotherCustomer_ThrowsNotFound()
    {
        _user.CustomerId.Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<NotFoundException>(HandleAsync);

        Assert.Equal(10, _stock.AvailableQuantity);
    }

    [Fact]
    public async Task Handle_AdminOnOrderOfAnotherCustomer_Confirms()
    {
        _user.IsAdmin.Returns(true);
        _user.CustomerId.Returns((Guid?)null);

        var response = await HandleAsync();

        Assert.Equal("Confirmed", response.Status);
    }

    private Task<OrderResponse> HandleAsync() =>
        new ConfirmOrderCommandHandler(
            _user, _orders, _stocks, _unitOfWork, new FakeTimeProvider(Now), new FakeLogger<ConfirmOrderCommandHandler>())
            .Handle(new ConfirmOrderCommand(_order.Id), CancellationToken.None);
}
