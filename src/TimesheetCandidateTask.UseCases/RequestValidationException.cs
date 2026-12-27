using FluentValidation.Results;

namespace TimesheetCandidateTask.UseCases;

public sealed class RequestValidationException : ArgumentException
{
    public RequestValidationException(IEnumerable<ValidationFailure> failures)
        : base(string.Join(" ", failures.Select(failure => failure.ErrorMessage)))
    {
        Failures = failures.ToList();
    }

    public IReadOnlyList<ValidationFailure> Failures { get; }
}
