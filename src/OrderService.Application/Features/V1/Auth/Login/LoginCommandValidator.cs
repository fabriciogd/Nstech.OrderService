using FluentValidation;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;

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
            .MaximumLength(User.UsernameMaxLength)
            .WithMessage(string.Format(Message.UsernameTooLong, User.UsernameMaxLength));

        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(Message.PasswordRequired)
            .MaximumLength(PasswordMaxLength)
            .WithMessage(string.Format(Message.PasswordTooLong, PasswordMaxLength));
    }
}
