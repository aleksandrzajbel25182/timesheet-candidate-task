using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;

namespace TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<IDbContext, TimesheetDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IReadOnlyDbContext, TimesheetReadOnlyDbContext>();
        return services;
    }
}
