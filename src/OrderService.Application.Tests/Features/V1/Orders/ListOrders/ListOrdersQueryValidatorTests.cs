using FluentValidation.TestHelper;
using OrderService.Application.Features.V1.Orders.ListOrders;
using OrderService.Domain.Enums;

namespace OrderService.Application.Tests.Features.V1.Orders.ListOrders;

public sealed class ListOrdersQueryValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private readonly ListOrdersQueryValidator _validator = new();

    [Fact]
    public void Validate_Defaults_Passes() =>
        _validator.TestValidate(new ListOrdersQuery()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Validate_AllFilters_Passes() =>
        _validator.TestValidate(new ListOrdersQuery(Guid.NewGuid(), OrderStatus.Placed, Now.AddDays(-1), Now))
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ListOrdersQuery.MaxPage + 1)]
    public void Validate_InvalidPage_Fails(int page) =>
        _validator.TestValidate(new ListOrdersQuery(Page: page)).ShouldHaveValidationErrorFor(q => q.Page);

    [Fact]
    public void Validate_MaxPageWithMaxPageSize_Passes() =>
        _validator.TestValidate(new ListOrdersQuery(Page: ListOrdersQuery.MaxPage, PageSize: ListOrdersQuery.MaxPageSize))
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0)]
    [InlineData(ListOrdersQuery.MaxPageSize + 1)]
    public void Validate_InvalidPageSize_Fails(int pageSize) =>
        _validator.TestValidate(new ListOrdersQuery(PageSize: pageSize)).ShouldHaveValidationErrorFor(q => q.PageSize);

    [Fact]
    public void Validate_UndefinedStatus_Fails() =>
        _validator.TestValidate(new ListOrdersQuery(Status: (OrderStatus)99)).ShouldHaveValidationErrorFor(q => q.Status);

    [Fact]
    public void Validate_ToBeforeFrom_Fails() =>
        _validator.TestValidate(new ListOrdersQuery(From: Now, To: Now.AddDays(-1))).ShouldHaveValidationErrorFor(q => q.To);

    [Fact]
    public void Validate_ToEqualToFrom_Passes() =>
        _validator.TestValidate(new ListOrdersQuery(From: Now, To: Now)).ShouldNotHaveAnyValidationErrors();
}
