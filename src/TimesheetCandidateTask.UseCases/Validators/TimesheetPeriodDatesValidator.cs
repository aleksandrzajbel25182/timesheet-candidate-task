using FluentValidation;

namespace TimesheetCandidateTask.UseCases.Validators;

public sealed class TimesheetPeriodDatesValidator : AbstractValidator<TimesheetPeriodDates>
{
    public TimesheetPeriodDatesValidator()
    {
        RuleFor(period => period.PeriodStart)
            .Must(BeMonthStart)
            .WithMessage("Начало периода должно приходиться на первый день месяца.");

        RuleForEach(period => period.Dates)
            .Must((period, date) => BeInPeriod(period.PeriodStart, date))
            .WithMessage((period, date) => DayOutsidePeriodMessage(date, period.PeriodStart));
    }

    private static bool BeMonthStart(DateTime periodStart) => periodStart.Date.Day == 1;

    private static bool BeInPeriod(DateTime periodStart, DateTime date) =>
        date.Date >= periodStart.Date && date.Date < periodStart.Date.AddMonths(1);

    private static string DayOutsidePeriodMessage(DateTime date, DateTime periodStart) =>
        $"День {date:dd.MM.yyyy} не относится к месяцу табеля {periodStart:MM.yyyy}.";
}
