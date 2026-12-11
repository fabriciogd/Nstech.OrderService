using OrderService.Domain.Common;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public class EmailTests
{
    [Fact]
    public void Create_ValidAddress_TrimsAndLowercases()
    {
        var email = Email.Create("  Ana.Souza@Example.com ");

        Assert.Equal("ana.souza@example.com", email.Value);
        Assert.Equal(Email.Create("ana.souza@example.com"), email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("Ana <ana@example.com>")]
    public void Create_InvalidAddress_Throws(string? value) =>
        Assert.Throws<DomainException>(() => Email.Create(value!));

    [Fact]
    public void Create_TooLong_Throws()
    {
        var value = new string('a', Email.MaxLength) + "@example.com";

        Assert.Throws<DomainException>(() => Email.Create(value));
    }
}
