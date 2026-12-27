using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace TimesheetCandidateTask.UseCases;

public static class DependencyInjection
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ITimesheetService, TimesheetService>();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddAutoMapper(typeof(DependencyInjection).Assembly);
        return services;
    }
}
