using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Wpf.Application;

namespace TimesheetCandidateTask.Wpf.ViewModels;

public sealed class TimesheetLineViewModel : ObservableObject
{
    private readonly TimesheetLineResponse _line;
    private readonly Action _changed;
    private string? _firstDayComment;
    private string? _secondDayComment;

    public TimesheetLineViewModel(TimesheetLineResponse line, Action changed)
    {
        _line = line;
        _changed = changed;
        _firstDayComment = FirstDay.Comment;
        _secondDayComment = SecondDay.Comment;
    }

    public int LineId => _line.Id;
    public Guid EmployeeId => _line.EmployeeId;
    public string EmployeeName => DemoTimesheet.EmployeeName(_line.EmployeeId);
    public decimal FirstDayHours => FirstDay.Hours;
    public decimal SecondDayHours => SecondDay.Hours;
    public decimal WorkedHours => _line.Totals.WorkedHours;
    public decimal HolidayHours => _line.Totals.HolidayHours;
    public decimal TotalHours => _line.Totals.TotalHours;

    public string? FirstDayComment
    {
        get => _firstDayComment;
        set
        {
            if (SetProperty(ref _firstDayComment, value))
            {
                _changed();
            }
        }
    }

    public string? SecondDayComment
    {
        get => _secondDayComment;
        set
        {
            if (SetProperty(ref _secondDayComment, value))
            {
                _changed();
            }
        }
    }

    public SaveTimesheetLineRequest ToSaveRequest() => new(
        _line.EmployeeId,
        _line.PositionId,
        _line.EmploymentType,
        _line.IsNight,
        _line.Days.Select(day => day.Date == FirstDay.Date ? day with { Comment = _firstDayComment }
                : day.Date == SecondDay.Date ? day with { Comment = _secondDayComment } : day)
            .Select(day => new SaveTimesheetDayRequest(day.Date, day.Hours, day.DayType, day.AbsenceCode, day.Comment))
            .ToList());

    private TimesheetDayResponse FirstDay => _line.Days.Single(day => day.Date.Date == DemoTimesheet.FirstDayDate);
    private TimesheetDayResponse SecondDay => _line.Days.Single(day => day.Date.Date == DemoTimesheet.SecondDayDate);
}
