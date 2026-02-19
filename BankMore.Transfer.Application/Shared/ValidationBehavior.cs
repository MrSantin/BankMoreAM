using FluentValidation;
using MediatR;
using System.Net;
using System.Reflection;

namespace BankMore.Transfer.Application.Shared;

public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!_validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, ct)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count != 0)
        {
            return CreateErrorResponse(failures);
        }

        return await next();
    }

    private TResponse CreateErrorResponse(IEnumerable<FluentValidation.Results.ValidationFailure> failures)
    {
        // Agrupa as mensagens de erro
        var errorMessage = string.Join(" | ", failures.Select(f => f.ErrorMessage));

        var method = typeof(TResponse).GetMethod("Fail", BindingFlags.Public | BindingFlags.Static);

        if (method != null)
        {
            // Invoca: Fail(HttpStatusCode.BadRequest, "ValidationError", "Mensagem...")
            return (TResponse)method.Invoke(null, new object[]
            {
                HttpStatusCode.BadRequest,
                "ValidationError",
                errorMessage
            })!;
        }

        throw new ValidationException(failures);
    }
}