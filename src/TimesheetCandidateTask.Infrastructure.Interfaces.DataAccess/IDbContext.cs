using Microsoft.EntityFrameworkCore;
using TimesheetCandidateTask.Domain;

namespace TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;

public interface IDbContext
{
    DbSet<Timesheet> Timesheets { get; }
    DbSet<TimesheetLine> TimesheetLines { get; }
    DbSet<TimesheetDay> TimesheetDays { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
