using FluentValidation;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Features.V1.Auth.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    /// <summary>Limita o custo do hash em uma rota que não exige autenticação.</summary>
    public const int PasswordMaxLength = 128;

    public LoginCommandValidator()
    {
        RuleFor(command => command.Username)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(Message.UsernameRequired)
            .MaximumLength(Username.MaxLength)
            .WithMessage(string.Format(Message.UsernameTooLong, Username.MaxLength));

        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(Message.PasswordRequired)
            .MaximumLength(PasswordMaxLength)
            .WithMessage(string.Format(Message.PasswordTooLong, PasswordMaxLength));
    }
}
