using TimesheetCandidateTask.Contracts;

namespace TimesheetCandidateTask.Domain;

public sealed class Timesheet
{
    public int Id { get; set; }
    public Guid RetailId { get; set; }
    public DateTime PeriodStart { get; set; }
    public TimesheetStatus Status { get; set; } = TimesheetStatus.Draft;
    public List<TimesheetLine> Lines { get; set; } = new();

    public bool HasEmployee(Guid employeeId) => Lines.Any(line => line.EmployeeId == employeeId);

    public void AddLine(TimesheetLine line)
    {
        if (HasEmployee(line.EmployeeId))
            throw new InvalidOperationException("Строка этого сотрудника уже есть в табеле.");

        Lines.Add(line);
    }
}

public sealed class TimesheetLine
{
    public int Id { get; set; }
    public int TimesheetId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid PositionId { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public bool IsNight { get; set; }
    public List<TimesheetDay> Days { get; set; } = new();
}

public sealed class TimesheetDay
{
    public int Id { get; set; }
    public int TimesheetLineId { get; set; }
    public DateTime Date { get; set; }
    public decimal Hours { get; set; }
    public TimesheetDayType DayType { get; set; }
    public string? AbsenceCode { get; set; }
    public string? Comment { get; set; }
}
