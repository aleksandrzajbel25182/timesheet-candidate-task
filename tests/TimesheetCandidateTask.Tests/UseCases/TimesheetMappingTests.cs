using AutoMapper;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Domain;
using TimesheetCandidateTask.UseCases.Mapping;
using Xunit;

namespace TimesheetCandidateTask.Tests.UseCases;

/// <summary>Профиль маппинга UseCases: сущности → ответы, запросы → сущности.</summary>
public sealed class TimesheetMappingTests
{
    private static MapperConfiguration CreateConfiguration() => new(cfg => cfg.AddProfile<TimesheetMappingProfile>());

    [Fact]
    public void Profile_configuration_is_valid()
    {
        CreateConfiguration().AssertConfigurationIsValid();
    }

    [Fact]
    public void Line_response_carries_calculated_totals_and_days_sorted_by_date()
    {
        var line = new TimesheetLine
        {
            Days = new List<TimesheetDay>
            {
                new() { Date = new DateTime(2026, 1, 2), Hours = 8, DayType = TimesheetDayType.Workday },
                new() { Date = new DateTime(2026, 1, 1), Hours = 8, DayType = TimesheetDayType.Holiday, Comment = "Инвентаризация" }
            }
        };

        var response = CreateConfiguration().CreateMapper().Map<TimesheetLineResponse>(line);

        Assert.Equal((8m, 8m, 16m), (response.Totals.WorkedHours, response.Totals.HolidayHours, response.Totals.TotalHours));
        Assert.Equal(new[] { new DateTime(2026, 1, 1), new DateTime(2026, 1, 2) }, response.Days.Select(day => day.Date));
        Assert.Equal("Инвентаризация", response.Days.First().Comment);
    }

    [Fact]
    public void Timesheet_response_lists_lines_sorted_by_id()
    {
        var timesheet = new Timesheet
        {
            Lines = new List<TimesheetLine> { new() { Id = 7 }, new() { Id = 2 }, new() { Id = 1 } }
        };

        var response = CreateConfiguration().CreateMapper().Map<TimesheetResponse>(timesheet);

        Assert.Equal(new[] { 1, 2, 7 }, response.Lines.Select(line => line.Id));
    }

    [Fact]
    public void Line_request_is_mapped_to_new_entity_with_days_cut_to_date()
    {
        var request = new AddTimesheetLineRequest(Guid.NewGuid(), Guid.NewGuid(), EmploymentType.Main, IsNight: true, new[]
        {
            new SaveTimesheetDayRequest(new DateTime(2026, 1, 2, 15, 30, 0), 7.5m, TimesheetDayType.Workday, null, "Смена 2")
        });

        var line = CreateConfiguration().CreateMapper().Map<TimesheetLine>(request);

        Assert.Equal((0, 0, true), (line.Id, line.TimesheetId, line.IsNight));
        var day = Assert.Single(line.Days);
        Assert.Equal((0, new DateTime(2026, 1, 2), 7.5m, "Смена 2"), (day.Id, day.Date, day.Hours, day.Comment));
    }

    [Fact]
    public void Mapping_line_request_onto_existing_entity_keeps_its_keys_and_replaces_days()
    {
        var line = new TimesheetLine
        {
            Id = 5,
            TimesheetId = 3,
            Days = new List<TimesheetDay> { new() { Id = 9, TimesheetLineId = 5, Date = new DateTime(2026, 1, 1) } }
        };
        var request = new SaveTimesheetLineRequest(line.EmployeeId, Guid.NewGuid(), EmploymentType.PartTime, IsNight: true, new[]
        {
            new SaveTimesheetDayRequest(new DateTime(2026, 1, 2), 8, TimesheetDayType.Workday, null, null)
        });

        CreateConfiguration().CreateMapper().Map(request, line);

        Assert.Equal((5, 3, EmploymentType.PartTime, true), (line.Id, line.TimesheetId, line.EmploymentType, line.IsNight));
        var day = Assert.Single(line.Days);
        Assert.Equal(new DateTime(2026, 1, 2), day.Date);
    }
}
