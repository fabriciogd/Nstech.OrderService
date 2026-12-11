using OrderService.Domain.Common;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public class CurrencyTests
{
    [Fact]
    public void Create_ValidCode_TrimsAndUppercases()
    {
        var currency = Currency.Create(" brl ");

        Assert.Equal("BRL", currency.Code);
        Assert.Equal(Currency.Create("BRL"), currency);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("BR")]
    [InlineData("BRLL")]
    [InlineData("B1L")]
    public void Create_InvalidCode_Throws(string? code)
    {
        var exception = Assert.Throws<DomainException>(() => Currency.Create(code!));

        Assert.Equal(Message.CurrencyInvalid, exception.Message);
    }
}
