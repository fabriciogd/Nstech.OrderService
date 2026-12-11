using Microsoft.AspNetCore.Identity;
using OrderService.Application.Abstractions;

namespace OrderService.Infrastructure.Security;

/// <summary>PBKDF2 com salt aleatório, usando a implementação do ASP.NET Core Identity.</summary>
public sealed class PasswordHasher : IPasswordHasher
{
    // O hasher do Identity pede o usuário, mas não o usa no cálculo.
    private static readonly object User = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(User, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(User, passwordHash, password) != PasswordVerificationResult.Failed;
}
