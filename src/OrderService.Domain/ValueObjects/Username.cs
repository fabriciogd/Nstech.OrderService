using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Guardado como informado: o login exige a grafia exata.</summary>
public sealed record Username
{
    public const int MaxLength = 100;

    private Username(string value) => Value = value;

    public string Value { get; }

    public static Username Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(Message.UsernameRequired);
        }

        return value.Length <= MaxLength
            ? new Username(value)
            : throw new DomainException(string.Format(Message.UsernameTooLong, MaxLength));
    }

    public override string ToString() => Value;
}
