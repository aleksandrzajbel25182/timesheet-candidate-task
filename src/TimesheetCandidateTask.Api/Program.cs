using Microsoft.EntityFrameworkCore;
using TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;
using TimesheetCandidateTask.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDataAccess(builder.Configuration.GetConnectionString("TimesheetDatabase")!);
builder.Services.AddUseCases();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TimesheetDbContext>();
    db.Database.EnsureCreated();
    TimesheetSeeder.Seed(db);
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();

public partial class Program
{
}
