using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.Entities;

public class ProductTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));
    private static readonly Money Price = Money.Create(99.90m, Currency.Create("BRL"));

    [Fact]
    public void Create_ValidData_NormalizesTextAndStoresUtc()
    {
        var id = Guid.NewGuid();

        var product = Product.Create(id, " mou-wl ", "  Mouse sem fio ", Price, Now);

        Assert.Equal(id, product.Id);
        Assert.Equal("MOU-WL", product.Sku);
        Assert.Equal("Mouse sem fio", product.Name);
        Assert.Equal(Price, product.UnitPrice);
        Assert.True(product.IsActive);
        Assert.Equal(Now, product.CreatedAt);
        Assert.Equal(TimeSpan.Zero, product.CreatedAt.Offset);
    }

    [Fact]
    public void Create_Inactive_IsNotActive() =>
        Assert.False(Product.Create(Guid.NewGuid(), "SKU", "Nome", Price, Now, isActive: false).IsActive);

    [Fact]
    public void Create_EmptyId_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => Product.Create(Guid.Empty, "SKU", "Nome", Price, Now));

        Assert.Equal(Message.ProductIdRequired, exception.Message);
    }

    [Fact]
    public void Create_ZeroPrice_Throws()
    {
        var free = Money.Create(0, Price.Currency);

        var exception = Assert.Throws<DomainException>(
            () => Product.Create(Guid.NewGuid(), "SKU", "Nome", free, Now));

        Assert.Equal(Message.ProductPriceInvalid, exception.Message);
    }

    [Theory]
    [InlineData("", "Nome")]
    [InlineData("SKU", "   ")]
    public void Create_BlankText_Throws(string sku, string name) =>
        Assert.Throws<DomainException>(() => Product.Create(Guid.NewGuid(), sku, name, Price, Now));

    [Theory]
    [InlineData(Product.SkuMaxLength + 1, 1)]
    [InlineData(1, Product.NameMaxLength + 1)]
    public void Create_TextTooLong_Throws(int skuLength, int nameLength) =>
        Assert.Throws<DomainException>(() => Product.Create(
            Guid.NewGuid(), new string('a', skuLength), new string('a', nameLength), Price, Now));
}
