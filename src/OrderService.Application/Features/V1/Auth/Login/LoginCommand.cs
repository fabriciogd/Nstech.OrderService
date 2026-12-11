using System.Text;
using MediatR;

namespace OrderService.Application.Features.V1.Auth.Login;

public sealed record LoginCommand(string Username, string Password) : IRequest<LoginResponse>
{
    // O ToString gerado pelo record incluiria a senha.
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(nameof(Username)).Append(" = ").Append(Username);

        return true;
    }
}
