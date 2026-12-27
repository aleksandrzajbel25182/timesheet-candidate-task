using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TimesheetCandidateTask.Wpf.Services;
using TimesheetCandidateTask.Wpf.ViewModels;

namespace TimesheetCandidateTask.Wpf;

public static class DependencyInjection
{
    public static IServiceCollection AddTimesheetClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<ITimesheetApiClient, TimesheetApiClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Api:BaseUrl"]!);
        });
        services.AddTransient<TimesheetViewModel>();
        services.AddTransient<MainWindow>();
        return services;
    }
}
