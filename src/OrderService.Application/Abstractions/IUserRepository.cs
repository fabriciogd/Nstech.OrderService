using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Abstractions;

public interface IUserRepository
{
    /// <summary>Comparação exata: o nome de usuário é gravado como foi informado.</summary>
    Task<User?> GetByUsernameAsync(Username username, CancellationToken cancellationToken);
}
