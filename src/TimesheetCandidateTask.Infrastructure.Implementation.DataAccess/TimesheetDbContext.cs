using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TimesheetCandidateTask.Domain;
using TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;

namespace TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;

public sealed class TimesheetDbContext : DbContext, IDbContext
{
    public TimesheetDbContext(DbContextOptions<TimesheetDbContext> options) : base(options)
    {
    }

    public DbSet<Timesheet> Timesheets => Set<Timesheet>();
    public DbSet<TimesheetLine> TimesheetLines => Set<TimesheetLine>();
    public DbSet<TimesheetDay> TimesheetDays => Set<TimesheetDay>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Timesheet>(entity =>
        {
            entity.Property(x => x.PeriodStart).HasColumnType("date");
            entity.HasMany(x => x.Lines)
                .WithOne()
                .HasForeignKey(x => x.TimesheetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.RetailId, x.PeriodStart }).IsUnique();
        });

        modelBuilder.Entity<TimesheetLine>(entity =>
        {
            entity.HasMany(x => x.Days)
                .WithOne()
                .HasForeignKey(x => x.TimesheetLineId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.TimesheetId, x.EmployeeId }).IsUnique();
        });

        modelBuilder.Entity<TimesheetDay>(entity =>
        {
            entity.Property(x => x.Date).HasColumnType("date");
            entity.Property(x => x.Hours).HasPrecision(5, 2);
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new InvalidOperationException("Запись уже существует: нарушена уникальность", exception);
        }
    }
}
