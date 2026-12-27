using TimesheetCandidateTask.Domain;

namespace TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;

public interface IReadOnlyDbContext
{
    public IQueryable<Timesheet> Timesheets { get; }
    public IQueryable<TimesheetLine> TimesheetLines { get; }
    public IQueryable<TimesheetDay> TimesheetDays { get; }
}
