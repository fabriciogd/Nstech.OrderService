using OrderService.Domain.Common;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public class MoneyTests
{
    private static readonly Currency Brl = Currency.Create("BRL");

    [Theory]
    [InlineData("0")]
    [InlineData("10.99")]
    [InlineData("10.500")]
    public void Create_ValidAmount_KeepsAmountAndCurrency(string value)
    {
        var amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        var money = Money.Create(amount, Brl);

        Assert.Equal(amount, money.Amount);
        Assert.Equal(Brl, money.Currency);
    }

    [Fact]
    public void Create_NegativeAmount_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => Money.Create(-0.01m, Brl));

        Assert.Equal(Message.MoneyNegative, exception.Message);
    }

    [Fact]
    public void Create_TooManyDecimals_Throws() =>
        Assert.Throws<DomainException>(() => Money.Create(10.999m, Brl));
}
