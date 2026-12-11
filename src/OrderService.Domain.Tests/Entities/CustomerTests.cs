using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Tests.Entities;

public class CustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 9, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void Create_ValidData_NormalizesValues()
    {
        var id = Guid.NewGuid();

        var customer = Customer.Create(id, "  Ana Souza ", " Ana.Souza@Example.com ", Now);

        Assert.Equal(id, customer.Id);
        Assert.Equal("Ana Souza", customer.Name);
        Assert.Equal("ana.souza@example.com", customer.Email);
        Assert.Equal(Now, customer.CreatedAt);
        Assert.Equal(TimeSpan.Zero, customer.CreatedAt.Offset);
    }

    [Fact]
    public void Create_EmptyId_Throws()
    {
        var exception = Assert.Throws<DomainException>(
            () => Customer.Create(Guid.Empty, "Ana", "ana@example.com", Now));

        Assert.Equal(Message.CustomerIdRequired, exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_Throws(string name)
    {
        var exception = Assert.Throws<DomainException>(
            () => Customer.Create(Guid.NewGuid(), name, "ana@example.com", Now));

        Assert.Equal(Message.CustomerNameRequired, exception.Message);
    }

    [Fact]
    public void Create_NameTooLong_Throws()
    {
        var name = new string('a', Customer.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => Customer.Create(Guid.NewGuid(), name, "ana@example.com", Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("Ana <ana@example.com>")]
    public void Create_InvalidEmail_Throws(string email)
    {
        var exception = Assert.Throws<DomainException>(
            () => Customer.Create(Guid.NewGuid(), "Ana", email, Now));

        Assert.Equal(Message.CustomerEmailInvalid, exception.Message);
    }
}
