using System.Net;
using System.Net.Http.Json;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Infrastructure.Implementation.DataAccess;
using TimesheetCandidateTask.Tests.Infrastructure;
using Xunit;

namespace TimesheetCandidateTask.Tests.Api;

/// <summary>Контракт API на настоящих HTTP-запросах к приложению в памяти.</summary>
public sealed class TimesheetApiTests : ApiTestBase
{
    [Fact]
    public async Task Get_returns_seeded_timesheet_with_total_equal_to_entered_hours()
    {
        var timesheet = await GetTimesheetAsync();

        Assert.Equal(TimesheetStatus.Draft, timesheet.Status);
        var line = Assert.Single(timesheet.Lines);
        Assert.Equal(EmployeeId, line.EmployeeId);
        Assert.Equal((8m, 8m, 16m), (line.Totals.WorkedHours, line.Totals.HolidayHours, line.Totals.TotalHours));
    }

    [Fact]
    public async Task Get_returns_404_for_unknown_retail_and_400_for_period_not_on_month_start()
    {
        using var notFound = await Client.GetAsync($"api/timesheets?retailId={Guid.NewGuid()}&periodStart={PeriodStart:yyyy-MM-dd}");
        using var invalid = await Client.GetAsync($"api/timesheets?retailId={RetailId}&periodStart=2026-01-15");

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Equal("Табель за указанный месяц не найден.", await ReadErrorAsync(notFound));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("Начало периода должно приходиться на первый день месяца.", await ReadErrorAsync(invalid));
    }

    // Сценарий 1: повторная строка сотрудника не создаётся.

    [Fact]
    public async Task AddLine_for_employee_already_in_timesheet_returns_409_and_keeps_single_line()
    {
        using var response = await Client.PostAsJsonAsync(LinesRoute, NewLine(EmployeeId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Строка этого сотрудника уже есть в табеле.", await ReadErrorAsync(response));
        Assert.Equal(EmployeeId, Assert.Single((await GetTimesheetAsync()).Lines).EmployeeId);
    }

    [Fact]
    public async Task Concurrent_AddLine_for_same_employee_leaves_single_line()
    {
        var employeeId = Guid.NewGuid();
        using var first = Factory.CreateClient();
        using var second = Factory.CreateClient();

        var responses = await Task.WhenAll(
            first.PostAsJsonAsync(LinesRoute, NewLine(employeeId)),
            second.PostAsJsonAsync(LinesRoute, NewLine(employeeId)));

        Assert.Equal(
            new[] { HttpStatusCode.OK, HttpStatusCode.Conflict },
            responses.Select(response => response.StatusCode).OrderBy(statusCode => statusCode));
        var timesheet = await GetTimesheetAsync();
        Assert.Equal(2, timesheet.Lines.Count);
        Assert.Single(timesheet.Lines.Where(line => line.EmployeeId == employeeId));
    }

    [Fact]
    public async Task AddLine_with_day_outside_period_returns_400()
    {
        using var response = await Client.PostAsJsonAsync(LinesRoute, NewLine(Guid.NewGuid(), new DateTime(2026, 2, 1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("День 01.02.2026 не относится к месяцу табеля 01.2026.", await ReadErrorAsync(response));
    }

    // Сценарий 3: комментарий попадает в запрошенный день.

    [Fact]
    public async Task UpdateComment_changes_only_the_requested_day()
    {
        var lineId = (await GetTimesheetAsync()).Lines.First().Id;

        var timesheet = await ReadTimesheetAsync(await Client.PutAsJsonAsync(CommentRoute(lineId), new UpdateDayCommentRequest(FirstDay, "Ночная инвентаризация")));

        var line = Assert.Single(timesheet.Lines);
        Assert.Equal("Ночная инвентаризация", line.Days.Single(day => day.Date == FirstDay).Comment);
        Assert.Null(line.Days.Single(day => day.Date == SecondDay).Comment);
        Assert.Null(line.Days.Single(day => day.Date == new DateTime(2026, 1, 3)).Comment);

        timesheet = await ReadTimesheetAsync(await Client.PutAsJsonAsync(CommentRoute(lineId), new UpdateDayCommentRequest(SecondDay, "Смена 2")));

        line = Assert.Single(timesheet.Lines);
        Assert.Equal("Ночная инвентаризация", line.Days.Single(day => day.Date == FirstDay).Comment);
        Assert.Equal("Смена 2", line.Days.Single(day => day.Date == SecondDay).Comment);
    }

    [Fact]
    public async Task UpdateComment_returns_400_for_day_outside_period_and_404_for_missing_day()
    {
        var lineId = (await GetTimesheetAsync()).Lines.First().Id;
        using var outside = await Client.PutAsJsonAsync(CommentRoute(lineId), new UpdateDayCommentRequest(SecondDay.AddMonths(1), "Не тот месяц"));
        using var missing = await Client.PutAsJsonAsync(CommentRoute(lineId), new UpdateDayCommentRequest(new DateTime(2026, 1, 5), "Нет такого дня"));

        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("День табеля не найден.", await ReadErrorAsync(missing));
    }

    [Fact]
    public async Task Save_creates_missing_timesheet()
    {
        var retailId = Guid.NewGuid();
        var request = new SaveTimesheetRequest(retailId, PeriodStart, TimesheetStatus.Draft, new[]
        {
            new SaveTimesheetLineRequest(Guid.NewGuid(), PositionId, EmploymentType.Main, false, new[]
            {
                new SaveTimesheetDayRequest(SecondDay, 7.5m, TimesheetDayType.Workday, null, null)
            })
        });

        var created = await ReadTimesheetAsync(await Client.PutAsJsonAsync("api/timesheets", request));

        Assert.NotEqual(0, created.Id);
        Assert.Equal(7.5m, Assert.Single(created.Lines).Totals.TotalHours);
        var reloaded = await Client.GetFromJsonAsync<TimesheetResponse>($"api/timesheets?retailId={retailId}&periodStart={PeriodStart:yyyy-MM-dd}");
        Assert.Equal(created.Id, reloaded!.Id);
    }

    [Fact]
    public async Task Save_replaces_content_and_keeps_line_id_of_existing_employee()
    {
        var seeded = await GetTimesheetAsync();
        var request = ToSaveRequest(seeded);
        var line = request.Lines.First();

        var saved = await ReadTimesheetAsync(await Client.PutAsJsonAsync("api/timesheets", request with
        {
            Lines = new[] { line with { Days = line.Days.Select(day => day.Date == FirstDay ? day with { Hours = 4 } : day).ToList() } }
        }));

        var savedLine = Assert.Single(saved.Lines);
        Assert.Equal(seeded.Lines.First().Id, savedLine.Id);
        Assert.Equal((8m, 4m, 12m), (savedLine.Totals.WorkedHours, savedLine.Totals.HolidayHours, savedLine.Totals.TotalHours));
    }

    [Fact]
    public async Task Save_with_same_employee_twice_returns_400()
    {
        var line = ToSaveRequest(await GetTimesheetAsync()).Lines.First();

        using var response = await Client.PutAsJsonAsync("api/timesheets", new SaveTimesheetRequest(RetailId, PeriodStart, TimesheetStatus.Draft, new[] { line, line }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Один и тот же сотрудник указан в табеле больше одного раза.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Approved_timesheet_rejects_save_add_line_and_comment_with_409()
    {
        var lineId = (await ApproveTimesheetAsync()).Lines.First().Id;
        var approved = await GetTimesheetAsync();

        using var save = await Client.PutAsJsonAsync("api/timesheets", ToSaveRequest(approved, TimesheetStatus.Draft));
        using var addLine = await Client.PostAsJsonAsync(LinesRoute, NewLine(Guid.NewGuid()));
        using var comment = await Client.PutAsJsonAsync(CommentRoute(lineId), new UpdateDayCommentRequest(FirstDay, "Правка"));

        foreach (var response in new[] { save, addLine, comment })
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("Утверждённый табель нельзя изменять.", await ReadErrorAsync(response));
        }

        Assert.Equal("Инвентаризация", Assert.Single((await GetTimesheetAsync()).Lines).Days.Single(day => day.Date == FirstDay).Comment);
    }
}
