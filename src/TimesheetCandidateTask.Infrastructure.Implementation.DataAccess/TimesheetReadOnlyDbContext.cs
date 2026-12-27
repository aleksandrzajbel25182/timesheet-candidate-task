using TimesheetCandidateTask.Domain;
using TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;

internal class TimesheetReadOnlyDbContext : IReadOnlyDbContext
{
    private readonly TimesheetDbContext _context;

    public TimesheetReadOnlyDbContext(TimesheetDbContext context)
    {
        _context = context;
    }

    public IQueryable<Timesheet> Timesheets => _context.Timesheets.AsNoTracking();
    public IQueryable<TimesheetLine> TimesheetLines => _context.TimesheetLines.AsNoTracking();
    public IQueryable<TimesheetDay> TimesheetDays => _context.TimesheetDays.AsNoTracking();
}
