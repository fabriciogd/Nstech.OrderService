using OrderService.Domain.Common;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public class PasswordHashTests
{
    [Fact]
    public void ToString_DoesNotExposeValue()
    {
        var hash = PasswordHash.Create("stored-hash");

        Assert.Equal("stored-hash", hash.Value);
        Assert.DoesNotContain("stored-hash", hash.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Blank_Throws(string? value) =>
        Assert.Throws<DomainException>(() => PasswordHash.Create(value!));

    [Fact]
    public void Create_TooLong_Throws() =>
        Assert.Throws<DomainException>(() => PasswordHash.Create(new string('a', PasswordHash.MaxLength + 1)));
}
