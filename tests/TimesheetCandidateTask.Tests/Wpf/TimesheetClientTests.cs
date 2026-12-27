using System.Net.Http;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Tests.Infrastructure;
using TimesheetCandidateTask.Wpf.Services;
using TimesheetCandidateTask.Wpf.ViewModels;
using Xunit;

namespace TimesheetCandidateTask.Tests.Wpf;

public sealed class TimesheetClientTests : ApiTestBase
{
    private TimesheetViewModel CreateViewModel(HttpClient? http = null) =>
        new(new TimesheetApiClient(http ?? Factory.CreateClient()));

    private async Task<TimesheetViewModel> LoadViewModelAsync()
    {
        var viewModel = CreateViewModel();
        await viewModel.LoadAsync();
        return viewModel;
    }

    [Fact]
    public async Task Loaded_timesheet_shows_hours_and_totals_as_entered()
    {
        var viewModel = await LoadViewModelAsync();

        Assert.Equal("Черновик", viewModel.StatusText);
        var line = Assert.Single(viewModel.Lines);
        Assert.Equal("Иванов И.И.", line.EmployeeName);
        Assert.Equal((8m, 8m, 16m), (line.WorkedHours, line.HolidayHours, line.TotalHours));
        Assert.Equal(16m, viewModel.OverallTotal);
    }

    [Fact]
    public async Task Add_employee_twice_adds_distinct_employees_and_keeps_total()
    {
        var viewModel = await LoadViewModelAsync();

        await viewModel.AddEmployeeAsync();
        await viewModel.AddEmployeeAsync();

        Assert.Equal(new[] { "Иванов И.И.", "Петров П.П.", "Сидорова А.С." }, viewModel.Lines.Select(line => line.EmployeeName));
        Assert.Equal(16m, viewModel.OverallTotal);
        var stored = await GetTimesheetAsync();
        Assert.Equal(3, stored.Lines.Select(line => line.EmployeeId).Distinct().Count());
        Assert.Equal(16m, stored.Lines.Sum(line => line.Totals.TotalHours));
    }

    [Fact]
    public async Task Comment_of_each_day_is_saved_to_its_own_day()
    {
        var viewModel = await LoadViewModelAsync();
        viewModel.Lines[0].FirstDayComment = "Ночная инвентаризация";
        await viewModel.SaveAsync();
        viewModel.Lines[0].SecondDayComment = "Смена 2";
        await viewModel.SaveAsync();

        Assert.Equal("Изменения сохранены.", viewModel.Message);
        Assert.Equal("Ночная инвентаризация", viewModel.Lines[0].FirstDayComment);
        Assert.Equal("Смена 2", viewModel.Lines[0].SecondDayComment);
        var days = (await GetTimesheetAsync()).Lines.First().Days;
        Assert.Equal("Ночная инвентаризация", days.Single(day => day.Date == FirstDay).Comment);
        Assert.Equal("Смена 2", days.Single(day => day.Date == SecondDay).Comment);
        Assert.Null(days.Single(day => day.Date == new DateTime(2026, 1, 3)).Comment);
    }

    [Fact]
    public async Task Approve_saves_approved_status_and_locks_editing()
    {
        var viewModel = await LoadViewModelAsync();

        await viewModel.ApproveAsync();

        Assert.Equal("Табель утверждён.", viewModel.Message);
        Assert.Equal("Утверждён", viewModel.StatusText);
        Assert.False(viewModel.AddEmployeeCommand.CanExecute(null));
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.True(viewModel.IsReadOnly);
        Assert.Equal(TimesheetStatus.Approved, (await GetTimesheetAsync()).Status);
    }

    [Fact]
    public async Task Unavailable_api_is_reported_and_editing_stays_disabled()
    {
        var viewModel = CreateViewModel(new HttpClient { BaseAddress = new Uri("http://localhost:1") });

        await viewModel.LoadAsync();

        Assert.Contains("API недоступен", viewModel.Message);
        Assert.Empty(viewModel.Lines);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.True(viewModel.IsReadOnly);
    }

    [Fact]
    public async Task Lines_are_read_only_exactly_while_save_is_disabled()
    {
        var viewModel = CreateViewModel();
        Assert.True(viewModel.IsReadOnly);

        // Состояние фиксируется в момент уведомления: так виден и промежуток, пока выполняется операция.
        var observed = new List<(bool IsReadOnly, bool CanSave)>();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimesheetViewModel.IsReadOnly))
            {
                observed.Add((viewModel.IsReadOnly, viewModel.SaveCommand.CanExecute(null)));
            }
        };

        await viewModel.LoadAsync();
        await viewModel.ApproveAsync();

        Assert.Contains((IsReadOnly: false, CanSave: true), observed);
        Assert.Contains((IsReadOnly: true, CanSave: false), observed);
        Assert.DoesNotContain(observed, state => state.IsReadOnly == state.CanSave);
    }
}
