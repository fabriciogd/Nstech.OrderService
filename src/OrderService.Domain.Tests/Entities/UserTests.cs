using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Tests.Entities;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void CreateAdmin_ValidData_NormalizesValuesWithoutCustomer()
    {
        var user = User.CreateAdmin(Guid.NewGuid(), "  Admin ", "hash", Now);

        Assert.Equal("admin", user.Username);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Null(user.CustomerId);
        Assert.Equal(TimeSpan.Zero, user.CreatedAt.Offset);
    }

    [Fact]
    public void CreateCustomer_ValidData_LinksCustomer()
    {
        var customerId = Guid.NewGuid();

        var user = User.CreateCustomer(Guid.NewGuid(), "ana", "hash", customerId, Now);

        Assert.Equal(UserRole.Customer, user.Role);
        Assert.Equal(customerId, user.CustomerId);
    }

    [Fact]
    public void CreateCustomer_EmptyCustomerId_Throws()
    {
        var exception = Assert.Throws<DomainException>(
            () => User.CreateCustomer(Guid.NewGuid(), "ana", "hash", Guid.Empty, Now));

        Assert.Equal(Message.UserCustomerRequired, exception.Message);
    }

    [Fact]
    public void Create_EmptyId_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => User.CreateAdmin(Guid.Empty, "admin", "hash", Now));

        Assert.Equal(Message.UserIdRequired, exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankUsername_Throws(string username)
    {
        var exception = Assert.Throws<DomainException>(
            () => User.CreateAdmin(Guid.NewGuid(), username, "hash", Now));

        Assert.Equal(Message.UsernameRequired, exception.Message);
    }

    [Fact]
    public void Create_UsernameTooLong_Throws()
    {
        var username = new string('a', User.UsernameMaxLength + 1);

        Assert.Throws<DomainException>(() => User.CreateAdmin(Guid.NewGuid(), username, "hash", Now));
    }

    [Fact]
    public void Create_BlankPasswordHash_Throws()
    {
        var exception = Assert.Throws<DomainException>(
            () => User.CreateAdmin(Guid.NewGuid(), "admin", " ", Now));

        Assert.Equal(Message.PasswordHashRequired, exception.Message);
    }
}
