using System.Collections.ObjectModel;
using System.Net.Http;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Wpf.Application;
using TimesheetCandidateTask.Wpf.Services;

namespace TimesheetCandidateTask.Wpf.ViewModels;

public sealed class TimesheetViewModel : ObservableObject
{
    private readonly ITimesheetApiClient _api;
    private string _message = "Табель загружается…";
    private TimesheetStatus _status;
    private bool _isLoaded;
    private bool _isBusy;

    public TimesheetViewModel(ITimesheetApiClient api)
    {
        _api = api;
        LoadCommand = new RelayCommand(LoadAsync, () => !IsBusy);
        AddEmployeeCommand = new RelayCommand(AddEmployeeAsync, CanEdit);
        SaveCommand = new RelayCommand(SaveAsync, CanEdit);
        ApproveCommand = new RelayCommand(ApproveAsync, CanEdit);
    }

    public ObservableCollection<TimesheetLineViewModel> Lines { get; } = new();
    public RelayCommand LoadCommand { get; }
    public RelayCommand AddEmployeeCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand ApproveCommand { get; }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public string StatusText => !_isLoaded ? "—" : _status == TimesheetStatus.Draft ? "Черновик" : "Утверждён";
    public decimal OverallTotal => Lines.Sum(line => line.TotalHours);
    public bool IsReadOnly => !CanEdit();

    private bool IsBusy => _isBusy;
    private bool CanEdit() => _isLoaded && !IsBusy && _status == TimesheetStatus.Draft;

    public Task LoadAsync() => RunAsync("загрузить табель", async () =>
    {
        var timesheet = await _api.GetAsync(DemoTimesheet.RetailId, DemoTimesheet.PeriodStart, CancellationToken.None);
        if (timesheet is null)
        {
            _isLoaded = false;
            Lines.Clear();
            Message = $"Табель за {DemoTimesheet.PeriodStart:MMMM yyyy} не найден.";
            return;
        }

        ShowTimesheet(timesheet);
        Message = "Табель загружен.";
    });

    public Task AddEmployeeAsync() => RunAsync("добавить сотрудника", async () =>
    {
        var employeeId = DemoTimesheet.FindEmployeeNotIn(Lines.Select(line => line.EmployeeId).ToList());
        if (employeeId is null)
        {
            Message = "Все сотрудники точки уже есть в табеле.";
            return;
        }

        var request = new AddTimesheetLineRequest(employeeId.Value, DemoTimesheet.PositionId, EmploymentType.Main, IsNight: false, DemoTimesheet.EmptyDays());
        ShowTimesheet(await _api.AddLineAsync(DemoTimesheet.RetailId, DemoTimesheet.PeriodStart, request, CancellationToken.None));
        Message = "Сотрудник добавлен.";
    });

    public Task SaveAsync() => RunAsync("сохранить изменения", async () =>
    {
        TimesheetResponse? timesheet = null;
        foreach (var line in Lines)
        {
            // Комментарии сохраняются точечной операцией — по одному дню строки.
            foreach (var (date, comment) in new[] { (DemoTimesheet.FirstDayDate, line.FirstDayComment), (DemoTimesheet.SecondDayDate, line.SecondDayComment) })
            {
                timesheet = await _api.UpdateCommentAsync(DemoTimesheet.RetailId, DemoTimesheet.PeriodStart, line.LineId, new UpdateDayCommentRequest(date, comment), CancellationToken.None);
            }
        }

        if (timesheet is not null)
        {
            ShowTimesheet(timesheet);
        }

        Message = "Изменения сохранены.";
    });

    public Task ApproveAsync() => RunAsync("утвердить табель", async () =>
    {
        var request = new SaveTimesheetRequest(DemoTimesheet.RetailId, DemoTimesheet.PeriodStart, TimesheetStatus.Approved, Lines.Select(line => line.ToSaveRequest()).ToList());
        ShowTimesheet(await _api.SaveAsync(request, CancellationToken.None));
        Message = "Табель утверждён.";
    });

    private async Task RunAsync(string operation, Func<Task> action)
    {
        _isBusy = true;
        NotifyStateChanged();
        try
        {
            await action();
        }
        catch (TimesheetApiException exception)
        {
            Message = $"Не удалось {operation}: {exception.Message}";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Message = $"API недоступен, не удалось {operation}. Запустите TimesheetCandidateTask.Api и повторите попытку.";
        }
        finally
        {
            _isBusy = false;
            NotifyStateChanged();
        }
    }

    private void ShowTimesheet(TimesheetResponse timesheet)
    {
        _status = timesheet.Status;
        _isLoaded = true;
        Lines.Clear();
        foreach (var line in timesheet.Lines)
        {
            Lines.Add(new TimesheetLineViewModel(line, () => Message = "Есть несохранённые изменения."));
        }

        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(OverallTotal));
        OnPropertyChanged(nameof(IsReadOnly));
        LoadCommand.RaiseCanExecuteChanged();
        AddEmployeeCommand.RaiseCanExecuteChanged();
        SaveCommand.RaiseCanExecuteChanged();
        ApproveCommand.RaiseCanExecuteChanged();
    }
}
