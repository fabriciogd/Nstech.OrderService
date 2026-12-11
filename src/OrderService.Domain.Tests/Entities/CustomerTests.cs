using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Tests.Entities;

public class CustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));
    private static readonly Email AnaEmail = Email.Create("ana.souza@example.com");

    [Fact]
    public void Create_ValidData_TrimsNameAndStoresUtc()
    {
        var id = Guid.NewGuid();

        var customer = Customer.Create(id, "  Ana Souza ", AnaEmail, Now);

        Assert.Equal(id, customer.Id);
        Assert.Equal("Ana Souza", customer.Name);
        Assert.Equal(AnaEmail, customer.Email);
        Assert.Equal(Now, customer.CreatedAt);
        Assert.Equal(TimeSpan.Zero, customer.CreatedAt.Offset);
    }

    [Fact]
    public void Create_EmptyId_Throws()
    {
        var exception = Assert.Throws<DomainException>(() => Customer.Create(Guid.Empty, "Ana", AnaEmail, Now));

        Assert.Equal(Message.CustomerIdRequired, exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_Throws(string name)
    {
        var exception = Assert.Throws<DomainException>(() => Customer.Create(Guid.NewGuid(), name, AnaEmail, Now));

        Assert.Equal(Message.CustomerNameRequired, exception.Message);
    }

    [Fact]
    public void Create_NameTooLong_Throws()
    {
        var name = new string('a', Customer.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => Customer.Create(Guid.NewGuid(), name, AnaEmail, Now));
    }
}
