using OrderService.Domain.Common;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.ValueObjects;

public class UsernameTests
{
    [Fact]
    public void Create_ValidValue_KeepsSpelling()
    {
        Assert.Equal("Admin", Username.Create("Admin").Value);
        Assert.NotEqual(Username.Create("admin"), Username.Create("Admin"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Blank_Throws(string? value) =>
        Assert.Throws<DomainException>(() => Username.Create(value!));

    [Fact]
    public void Create_TooLong_Throws() =>
        Assert.Throws<DomainException>(() => Username.Create(new string('a', Username.MaxLength + 1)));
}
