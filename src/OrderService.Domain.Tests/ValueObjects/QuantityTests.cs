using OrderService.Domain.Common;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public sealed class QuantityTests
{
    [Fact]
    public void Create_PositiveValue_KeepsValue() => Assert.Equal(3, Quantity.Create(3).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ZeroOrNegative_Throws(int value) =>
        Assert.Throws<DomainException>(() => Quantity.Create(value));
}
