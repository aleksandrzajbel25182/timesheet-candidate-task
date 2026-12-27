using FluentValidation;

namespace TimesheetCandidateTask.UseCases.Validators;

public static class ValidatorExtensions
{
    public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (!result.IsValid)
        {
            throw new RequestValidationException(result.Errors);
        }
    }
}
