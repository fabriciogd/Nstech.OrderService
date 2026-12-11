using OrderService.Domain.Common;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

/// <summary>Identidade de acesso à API; o cliente (<c>Customer</c>) é um conceito de negócio separado.</summary>
public sealed class User : IEntity
{
    public const int RoleMaxLength = 20;

    private User(Guid id, Username username, PasswordHash passwordHash, UserRole role, Guid? customerId, DateTimeOffset createdAt)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        Role = role;
        CustomerId = customerId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Username Username { get; private set; }

    public PasswordHash PasswordHash { get; private set; }

    public UserRole Role { get; private set; }

    /// <summary>Preenchido apenas para usuários com o papel <see cref="UserRole.Customer"/>.</summary>
    public Guid? CustomerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static User CreateAdmin(Guid id, Username username, PasswordHash passwordHash, DateTimeOffset now) =>
        Create(id, username, passwordHash, UserRole.Admin, null, now);

    public static User CreateCustomer(
        Guid id,
        Username username,
        PasswordHash passwordHash,
        Guid customerId,
        DateTimeOffset now) =>
        customerId == Guid.Empty
            ? throw new DomainException(Message.UserCustomerRequired)
            : Create(id, username, passwordHash, UserRole.Customer, customerId, now);

    private static User Create(
        Guid id,
        Username username,
        PasswordHash passwordHash,
        UserRole role,
        Guid? customerId,
        DateTimeOffset now) =>
        id == Guid.Empty
            ? throw new DomainException(Message.UserIdRequired)
            : new User(id, username, passwordHash, role, customerId, now.ToUniversalTime());
}
