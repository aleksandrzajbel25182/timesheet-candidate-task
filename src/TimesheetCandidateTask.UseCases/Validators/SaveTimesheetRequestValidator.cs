using FluentValidation;
using TimesheetCandidateTask.Contracts;

namespace TimesheetCandidateTask.UseCases.Validators;

public sealed class SaveTimesheetRequestValidator : AbstractValidator<SaveTimesheetRequest>
{
    public SaveTimesheetRequestValidator()
    {
        RuleFor(request => request.Lines)
            .Must(HaveUniqueEmployees)
            .WithMessage("Один и тот же сотрудник указан в табеле больше одного раза.");
    }

    private static bool HaveUniqueEmployees(IReadOnlyCollection<SaveTimesheetLineRequest> lines) =>
        lines.Select(line => line.EmployeeId).Distinct().Count() == lines.Count;
}
