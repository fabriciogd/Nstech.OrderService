namespace OrderService.Application.Exceptions;

/// <summary>Mesmo erro para usuário inexistente e senha errada, para não revelar quais usuários existem.</summary>
public sealed class InvalidCredentialsException() : Exception(Domain.Resources.Message.InvalidCredentials);
