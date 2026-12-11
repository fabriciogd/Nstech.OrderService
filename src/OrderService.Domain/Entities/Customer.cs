using System.Net.Mail;
using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Entities;

public sealed class Customer : IEntity
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 254;

    private Customer(Guid id, string name, string email, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Email = email;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Sempre em minúsculas, para que a unicidade não dependa da grafia.</summary>
    public string Email { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Customer Create(Guid id, string name, string email, DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException(Message.CustomerIdRequired);
        }

        return new Customer(id, NormalizeName(name), NormalizeEmail(email), now.ToUniversalTime());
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

    private static string NormalizeEmail(string email)
    {
        var trimmed = email?.Trim() ?? string.Empty;

        // A comparação com Address rejeita formatos como "Nome <a@b.com>".
        var isValid = trimmed.Length <= EmailMaxLength
            && MailAddress.TryCreate(trimmed, out var address)
            && address.Address == trimmed;

        return isValid
            ? trimmed.ToLowerInvariant()
            : throw new DomainException(Message.CustomerEmailInvalid);
    }
}
