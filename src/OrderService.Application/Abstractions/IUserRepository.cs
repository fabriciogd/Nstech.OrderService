using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;

public interface IUserRepository
{
    /// <summary>O nome de usuário deve chegar normalizado (<see cref="User.NormalizeUsername"/>).</summary>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken);
}
