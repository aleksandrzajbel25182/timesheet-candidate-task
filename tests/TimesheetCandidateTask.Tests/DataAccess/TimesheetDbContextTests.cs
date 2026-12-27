using Microsoft.EntityFrameworkCore;
using TimesheetCandidateTask.Domain;
using TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;
using TimesheetCandidateTask.Tests.Infrastructure;
using Xunit;

namespace TimesheetCandidateTask.Tests.DataAccess;

public sealed class TimesheetDbContextTests
{
    [Fact]
    public async Task Unique_index_rejects_second_line_of_employee_even_if_both_contexts_did_not_see_it()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"timesheet-db-tests-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<TimesheetDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        var employeeId = Guid.NewGuid();

        try
        {
            await using (var setup = new TimesheetDbContext(options))
            {
                await setup.Database.EnsureCreatedAsync();
                TimesheetSeeder.Seed(setup);
            }

            // Оба контекста читают табель до того, как кто-либо из них записал строку нового сотрудника.
            await using var first = new TimesheetDbContext(options);
            await using var second = new TimesheetDbContext(options);
            foreach (var context in new[] { first, second })
            {
                var timesheet = await context.Timesheets.Include(item => item.Lines).SingleAsync();
                context.TimesheetLines.Add(new TimesheetLine { TimesheetId = timesheet.Id, EmployeeId = employeeId, PositionId = TimesheetSeeder.PositionId });
            }

            await first.SaveChangesAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(() => second.SaveChangesAsync());
            await using var check = new TimesheetDbContext(options);
            Assert.Equal(2, await check.TimesheetLines.CountAsync());
        }
        finally
        {
            TimesheetApiFactory.DeleteDatabase(databasePath);
        }
    }
}
