using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OrderService.Application.Abstractions;
using OrderService.Application.Behaviors;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Application.Features.V1.Products.ListProducts;

namespace OrderService.Application.Tests.Behaviors;

public sealed class CachingBehaviorTests
{
    private const string Key = "v1:products:list:p2:s10";

    private static readonly ListProductCatalogQuery Query = new(2, 10);
    private static readonly PagedResponse<ProductCatalogResponse> Cached = new([], 2, 10, 1);
    private static readonly PagedResponse<ProductCatalogResponse> Fresh = new([], 2, 10, 2);

    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly FakeLogger<CachingBehavior<ListProductCatalogQuery, PagedResponse<ProductCatalogResponse>>> _logger = new();
    private int _handlerCalls;

    [Fact]
    public async Task Handle_CacheHit_ReturnsCachedWithoutCallingHandler()
    {
        _cache.GetAsync<PagedResponse<ProductCatalogResponse>>(Key, Arg.Any<CancellationToken>()).Returns(Cached);

        var response = await HandleAsync();

        Assert.Same(Cached, response);
        Assert.Equal(0, _handlerCalls);
    }

    [Fact]
    public async Task Handle_CacheMiss_CallsHandlerAndStoresForTenMinutes()
    {
        var response = await HandleAsync();

        Assert.Same(Fresh, response);
        await _cache.Received(1).SetAsync(Key, Fresh, TimeSpan.FromMinutes(10), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ReadFails_CallsHandlerAndLogsWarning()
    {
        _cache.GetAsync<PagedResponse<ProductCatalogResponse>>(Key, Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException());

        var response = await HandleAsync();

        Assert.Same(Fresh, response);
        Assert.Contains(_logger.Collector.GetSnapshot(), record => record.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task Handle_WriteFails_ReturnsHandlerResponse()
    {
        _cache.SetAsync(Key, Fresh, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException());

        var response = await HandleAsync();

        Assert.Same(Fresh, response);
        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    [Fact]
    public async Task Handle_HandlerFails_PropagatesWithoutStoring()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => HandleAsync(() => throw new InvalidOperationException("boom")));

        await _cache.DidNotReceiveWithAnyArgs()
            .SetAsync<PagedResponse<ProductCatalogResponse>>(default!, default!, default, default);
    }

    private Task<PagedResponse<ProductCatalogResponse>> HandleAsync(
        RequestHandlerDelegate<PagedResponse<ProductCatalogResponse>>? next = null) =>
        new CachingBehavior<ListProductCatalogQuery, PagedResponse<ProductCatalogResponse>>(_cache, _logger).Handle(
            Query,
            next ?? (() =>
            {
                _handlerCalls++;
                return Task.FromResult(Fresh);
            }),
            CancellationToken.None);
}
