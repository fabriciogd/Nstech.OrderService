using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.Entities;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));
    private static readonly Username Name = Username.Create("ana");
    private static readonly PasswordHash Hash = PasswordHash.Create("hash");

    [Fact]
    public void CreateAdmin_ValidData_KeepsValuesWithoutCustomer()
    {
        var user = User.CreateAdmin(Guid.NewGuid(), Name, Hash, Now);

        Assert.Equal(Name, user.Username);
        Assert.Equal(Hash, user.PasswordHash);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Null(user.CustomerId);
        Assert.Equal(TimeSpan.Zero, user.CreatedAt.Offset);
    }

    [Fact]
    public void CreateCustomer_ValidData_LinksCustomer()
    {
        var customerId = Guid.NewGuid();

        var user = User.CreateCustomer(Guid.NewGuid(), Name, Hash, customerId, Now);

        Assert.Equal(UserRole.Customer, user.Role);
        Assert.Equal(customerId, user.CustomerId);
    }

    [Fact]
    public void CreateAdmin_EmptyId_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => User.CreateAdmin(Guid.Empty, Name, Hash, Now));

        Assert.Equal(Message.UserIdRequired, exception.Message);
    }

    [Fact]
    public void CreateCustomer_EmptyCustomerId_Throws()
    {
        var exception = Assert.Throws<DomainException>(
            () => User.CreateCustomer(Guid.NewGuid(), Name, Hash, Guid.Empty, Now));

        Assert.Equal(Message.UserCustomerRequired, exception.Message);
    }
}
