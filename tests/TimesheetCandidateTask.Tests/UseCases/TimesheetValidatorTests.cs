using FluentValidation;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.UseCases;
using TimesheetCandidateTask.UseCases.Validators;
using Xunit;

namespace TimesheetCandidateTask.Tests.UseCases;

/// <summary>Правила запросов табеля в чистом виде, без API.</summary>
public sealed class TimesheetValidatorTests
{
    private static readonly DateTime PeriodStart = new(2026, 1, 1);

    [Fact]
    public async Task Period_not_starting_on_month_start_is_rejected()
    {
        var result = await new TimesheetPeriodDatesValidator().ValidateAsync(new TimesheetPeriodDates(new DateTime(2026, 1, 15), Enumerable.Empty<DateTime>()));

        Assert.Equal("Начало периода должно приходиться на первый день месяца.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public async Task Day_outside_period_is_rejected_with_its_date_named()
    {
        var result = await new TimesheetPeriodDatesValidator().ValidateAsync(new TimesheetPeriodDates(PeriodStart, new[] { PeriodStart, new DateTime(2026, 1, 31), new DateTime(2026, 2, 1) }));

        Assert.Equal("День 01.02.2026 не относится к месяцу табеля 01.2026.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public async Task Whole_period_with_its_days_is_accepted()
    {
        var result = await new TimesheetPeriodDatesValidator().ValidateAsync(new TimesheetPeriodDates(PeriodStart, new[] { PeriodStart, new DateTime(2026, 1, 31) }));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Same_employee_in_two_lines_is_rejected()
    {
        var line = new SaveTimesheetLineRequest(Guid.NewGuid(), Guid.NewGuid(), EmploymentType.Main, IsNight: false, Array.Empty<SaveTimesheetDayRequest>());
        var request = new SaveTimesheetRequest(Guid.NewGuid(), PeriodStart, TimesheetStatus.Draft, new[] { line, line });

        var result = await new SaveTimesheetRequestValidator().ValidateAsync(request);

        Assert.Equal("Один и тот же сотрудник указан в табеле больше одного раза.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public async Task Invalid_request_throws_RequestValidationException_listing_every_error()
    {
        IValidator<TimesheetPeriodDates> validator = new TimesheetPeriodDatesValidator();
        var request = new TimesheetPeriodDates(new DateTime(2026, 1, 15), new[] { new DateTime(2026, 1, 10) });

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => validator.EnsureValidAsync(request, CancellationToken.None));

        Assert.IsAssignableFrom<ArgumentException>(exception);
        Assert.Equal("Начало периода должно приходиться на первый день месяца. День 10.01.2026 не относится к месяцу табеля 01.2026.", exception.Message);
        Assert.Equal(2, exception.Failures.Count);
    }
}
