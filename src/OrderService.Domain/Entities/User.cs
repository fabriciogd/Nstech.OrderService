using OrderService.Domain.Common;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Entities;

/// <summary>Identidade de acesso à API; o cliente (<c>Customer</c>) é um conceito de negócio separado.</summary>
public sealed class User : IEntity
{
    public const int UsernameMaxLength = 100;
    public const int PasswordHashMaxLength = 256;
    public const int RoleMaxLength = 20;

    private User(Guid id, string username, string passwordHash, UserRole role, Guid? customerId, DateTimeOffset createdAt)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        Role = role;
        CustomerId = customerId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>Sempre em minúsculas, para que o login não dependa da grafia.</summary>
    public string Username { get; private set; }

    /// <summary>Hash gerado fora do domínio; a senha em texto nunca chega à entidade.</summary>
    public string PasswordHash { get; private set; }

    public UserRole Role { get; private set; }

    /// <summary>Preenchido apenas para usuários com o papel <see cref="UserRole.Customer"/>.</summary>
    public Guid? CustomerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static User CreateAdmin(Guid id, string username, string passwordHash, DateTimeOffset now) =>
        Create(id, username, passwordHash, UserRole.Admin, null, now);

    public static User CreateCustomer(
        Guid id,
        string username,
        string passwordHash,
        Guid customerId,
        DateTimeOffset now) =>
        customerId == Guid.Empty
            ? throw new DomainException(Message.UserCustomerRequired)
            : Create(id, username, passwordHash, UserRole.Customer, customerId, now);

    public static string NormalizeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new DomainException(Message.UsernameRequired);
        }

        var normalized = username.Trim().ToLowerInvariant();

        return normalized.Length <= UsernameMaxLength
            ? normalized
            : throw new DomainException(string.Format(Message.UsernameTooLong, UsernameMaxLength));
    }

    private static User Create(
        Guid id,
        string username,
        string passwordHash,
        UserRole role,
        Guid? customerId,
        DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException(Message.UserIdRequired);
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException(Message.PasswordHashRequired);
        }

        return new User(id, NormalizeUsername(username), passwordHash, role, customerId, now.ToUniversalTime());
    }
}
