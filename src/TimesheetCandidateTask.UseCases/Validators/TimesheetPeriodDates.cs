namespace TimesheetCandidateTask.UseCases.Validators;

/// <summary>
/// Период табеля и даты дней запроса: период задаётся первым днём месяца, каждый день относится к его месяцу.
/// </summary>
public sealed record TimesheetPeriodDates(DateTime PeriodStart, IEnumerable<DateTime> Dates);
