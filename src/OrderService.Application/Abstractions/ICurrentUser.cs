namespace OrderService.Application.Abstractions;

/// <summary>Usuário autenticado da requisição, lido das claims do token.</summary>
public interface ICurrentUser
{
    bool IsAdmin { get; }

    /// <summary>Preenchido apenas para usuários com o papel Customer.</summary>
    Guid? CustomerId { get; }
}
