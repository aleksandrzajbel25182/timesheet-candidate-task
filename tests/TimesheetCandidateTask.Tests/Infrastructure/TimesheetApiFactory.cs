using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;
using TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;

namespace TimesheetCandidateTask.Tests.Infrastructure;

/// <summary>
/// API в памяти на временной SQLite-базе: у каждого теста своя база,
/// которую при старте заполняет тот же сидер, что и настоящий API.
/// </summary>
public sealed class TimesheetApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"timesheet-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<TimesheetDbContext>>();
            services.AddDbContext<IDbContext, TimesheetDbContext>(options => options.UseSqlite($"Data Source={_databasePath}"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        DeleteDatabase(_databasePath);
    }

    /// <summary>Пул соединений держит файлы базы открытыми — сначала освобождаем их.</summary>
    public static void DeleteDatabase(string databasePath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var file in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(databasePath) + "*"))
        {
            File.Delete(file);
        }
    }
}
