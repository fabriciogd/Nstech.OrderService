using OrderService.Infrastructure.Security;

namespace OrderService.IntegrationTests.Security;

// Sem o trait de integração: não precisa de Docker e roda também no docker build.
public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("Ana@123");

        Assert.NotEqual("Ana@123", hash);
        Assert.True(_hasher.Verify(hash, "Ana@123"));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("Ana@123");

        Assert.False(_hasher.Verify(hash, "ana@123"));
    }

    [Fact]
    public void Hash_SamePassword_UsesDifferentSalts()
    {
        Assert.NotEqual(_hasher.Hash("Ana@123"), _hasher.Hash("Ana@123"));
    }
}
