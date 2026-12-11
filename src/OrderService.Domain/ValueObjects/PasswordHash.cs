using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Hash gerado fora do domínio; a senha em texto nunca chega à entidade.</summary>
public sealed record PasswordHash
{
    public const int MaxLength = 256;

    private PasswordHash(string value) => Value = value;

    public string Value { get; }

    public static PasswordHash Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(Message.PasswordHashRequired);
        }

        return value.Length <= MaxLength
            ? new PasswordHash(value)
            : throw new DomainException(string.Format(Message.PasswordHashTooLong, MaxLength));
    }

    // Evita que o hash vá parar em logs.
    public override string ToString() => "***";
}
