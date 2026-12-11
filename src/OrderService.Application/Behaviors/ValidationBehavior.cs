using FluentValidation;
using MediatR;

namespace OrderService.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(
            validators.Select(validator => validator.ValidateAsync(request, cancellationToken)));
        var failures = results.SelectMany(result => result.Errors).ToList();

        return failures.Count == 0
            ? await next()
            : throw new ValidationException(failures);
    }
}
