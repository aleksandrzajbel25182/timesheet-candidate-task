using System.Net;
using System.Net.Http.Json;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;
using Xunit;

namespace TimesheetCandidateTask.Tests.Infrastructure;

/// <summary>Демонстрационные идентификаторы и помощники запросов; фабрика API — своя на каждый тест.</summary>
public abstract class ApiTestBase : IDisposable
{
    protected static readonly Guid RetailId = TimesheetSeeder.RetailId;
    protected static readonly Guid EmployeeId = TimesheetSeeder.EmployeeId;
    protected static readonly Guid PositionId = TimesheetSeeder.PositionId;
    protected static readonly DateTime PeriodStart = new(2026, 1, 1);
    protected static readonly DateTime FirstDay = new(2026, 1, 1);
    protected static readonly DateTime SecondDay = new(2026, 1, 2);

    protected TimesheetApiFactory Factory { get; } = new();

    protected HttpClient Client => Factory.CreateClient();

    protected static string TimesheetRoute => $"api/timesheets?retailId={RetailId}&periodStart={PeriodStart:yyyy-MM-dd}";

    protected static string LinesRoute => $"api/timesheets/{RetailId}/{PeriodStart:yyyy-MM-dd}/lines";

    protected static string CommentRoute(int lineId) => $"{LinesRoute}/{lineId}/comment";

    /// <summary>Строка нового сотрудника: 8 часов в каждый из перечисленных дней.</summary>
    protected static AddTimesheetLineRequest NewLine(Guid employeeId, params DateTime[] dates) => new(
        employeeId, PositionId, EmploymentType.Main, IsNight: false,
        dates.Select(date => new SaveTimesheetDayRequest(date, 8, TimesheetDayType.Workday, null, null)).ToList());

    /// <summary>Табель в виде запроса на сохранение, с новым статусом или прежним.</summary>
    protected static SaveTimesheetRequest ToSaveRequest(TimesheetResponse timesheet, TimesheetStatus? status = null) => new(
        timesheet.RetailId, timesheet.PeriodStart, status ?? timesheet.Status,
        timesheet.Lines.Select(line => new SaveTimesheetLineRequest(
            line.EmployeeId, line.PositionId, line.EmploymentType, line.IsNight,
            line.Days.Select(day => new SaveTimesheetDayRequest(day.Date, day.Hours, day.DayType, day.AbsenceCode, day.Comment)).ToList())).ToList());

    protected async Task<TimesheetResponse> GetTimesheetAsync() =>
        (await Client.GetFromJsonAsync<TimesheetResponse>(TimesheetRoute))!;

    protected async Task<TimesheetResponse> ApproveTimesheetAsync() =>
        await ReadTimesheetAsync(await Client.PutAsJsonAsync("api/timesheets", ToSaveRequest(await GetTimesheetAsync(), TimesheetStatus.Approved)));

    protected static async Task<TimesheetResponse> ReadTimesheetAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TimesheetResponse>())!;
    }

    protected static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        Assert.False(response.IsSuccessStatusCode);
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Error;
    }

    public void Dispose() => Factory.Dispose();
}
