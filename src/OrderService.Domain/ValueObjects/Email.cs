using System.Net.Mail;
using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Sempre em minúsculas, para que a unicidade não dependa da grafia.</summary>
public sealed record Email
{
    public const int MaxLength = 254;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        // A comparação com Address rejeita formatos como "Nome <a@b.com>".
        var isValid = trimmed.Length <= MaxLength
            && MailAddress.TryCreate(trimmed, out var address)
            && address.Address == trimmed;

        return isValid
            ? new Email(trimmed.ToLowerInvariant())
            : throw new DomainException(Message.CustomerEmailInvalid);
    }

    public override string ToString() => Value;
}
