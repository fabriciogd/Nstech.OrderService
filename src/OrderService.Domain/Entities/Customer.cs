using OrderService.Domain.Common;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

public sealed class Customer : IEntity
{
    public const int NameMaxLength = 200;

    private Customer(Guid id, string name, Email email, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Email = email;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public Email Email { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Customer Create(Guid id, string name, Email email, DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException(Message.CustomerIdRequired);
        }

        return new Customer(id, NormalizeName(name), email, now.ToUniversalTime());
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(Message.CustomerNameRequired);
        }

        var trimmed = name.Trim();

        return trimmed.Length <= NameMaxLength
            ? trimmed
            : throw new DomainException(string.Format(Message.CustomerNameTooLong, NameMaxLength));
    }
}
