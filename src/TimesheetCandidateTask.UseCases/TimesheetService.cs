using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TimesheetCandidateTask.Domain;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Infrastructure.Interfaces.DataAccess;
using TimesheetCandidateTask.UseCases.Validators;

namespace TimesheetCandidateTask.UseCases;

public interface ITimesheetService
{
    public Task<TimesheetResponse?> GetAsync(Guid retailId, DateTime periodStart, CancellationToken cancellationToken);
    public Task<TimesheetResponse> SaveAsync(SaveTimesheetRequest request, CancellationToken cancellationToken);
    public Task<TimesheetResponse> AddLineAsync(Guid retailId, DateTime periodStart, AddTimesheetLineRequest request, CancellationToken cancellationToken);
    public Task<TimesheetResponse> UpdateDayCommentAsync(Guid retailId, DateTime periodStart, int lineId, UpdateDayCommentRequest request, CancellationToken cancellationToken);
}

public sealed class TimesheetService : ITimesheetService
{
    private readonly IDbContext _db;
    private readonly IReadOnlyDbContext _readOnlyDb;
    private readonly IMapper _mapper;
    private readonly IValidator<TimesheetPeriodDates> _periodValidator;
    private readonly IValidator<SaveTimesheetRequest> _saveValidator;

    public TimesheetService(IDbContext db, IReadOnlyDbContext readOnlyDb, IMapper mapper,
        IValidator<TimesheetPeriodDates> periodValidator, IValidator<SaveTimesheetRequest> saveValidator)
    {
        _db = db;
        _readOnlyDb = readOnlyDb;
        _mapper = mapper;
        _periodValidator = periodValidator;
        _saveValidator = saveValidator;
    }

    public async Task<TimesheetResponse?> GetAsync(Guid retailId, DateTime periodStart, CancellationToken cancellationToken)
    {
        await EnsureValidPeriodAsync(periodStart, Enumerable.Empty<DateTime>(), cancellationToken);
        var timesheet = await FindAsync(_readOnlyDb.Timesheets, retailId, periodStart, cancellationToken);
        return timesheet is null ? null : _mapper.Map<TimesheetResponse>(timesheet);
    }

    public async Task<TimesheetResponse> SaveAsync(SaveTimesheetRequest request, CancellationToken cancellationToken)
    {
        await EnsureValidPeriodAsync(request.PeriodStart, request.Lines.SelectMany(line => line.Days).Select(day => day.Date), cancellationToken);
        await _saveValidator.EnsureValidAsync(request, cancellationToken);

        var timesheet = await FindAsync(_db.Timesheets, request.RetailId, request.PeriodStart, cancellationToken);
        if (timesheet is null)
        {
            timesheet = new Timesheet
            {
                RetailId = request.RetailId,
                PeriodStart = request.PeriodStart.Date
            };
            _db.Timesheets.Add(timesheet);
        }
        else
        {
            EnsureEditable(timesheet);
        }

        ReplaceLines(timesheet, request.Lines);
        timesheet.Status = request.Status;
        await _db.SaveChangesAsync(cancellationToken);
        return _mapper.Map<TimesheetResponse>(timesheet);
    }

    public async Task<TimesheetResponse> AddLineAsync(Guid retailId, DateTime periodStart, AddTimesheetLineRequest request, CancellationToken cancellationToken)
    {
        await EnsureValidPeriodAsync(periodStart, request.Days.Select(day => day.Date), cancellationToken);

        var timesheet = await RequireAsync(retailId, periodStart, cancellationToken);
        EnsureEditable(timesheet);
        timesheet.AddLine(_mapper.Map<TimesheetLine>(request));
        await _db.SaveChangesAsync(cancellationToken);
        return _mapper.Map<TimesheetResponse>(timesheet);
    }

    public async Task<TimesheetResponse> UpdateDayCommentAsync(Guid retailId, DateTime periodStart, int lineId, UpdateDayCommentRequest request, CancellationToken cancellationToken)
    {
        await EnsureValidPeriodAsync(periodStart, new[] { request.Date }, cancellationToken);

        var timesheet = await RequireAsync(retailId, periodStart, cancellationToken);
        EnsureEditable(timesheet);

        var line = timesheet.Lines.SingleOrDefault(item => item.Id == lineId)
            ?? throw new KeyNotFoundException("Строка сотрудника не найдена.");
        var day = line.Days.SingleOrDefault(item => item.Date.Date == request.Date.Date)
            ?? throw new KeyNotFoundException("День табеля не найден.");

        day.Comment = request.Comment;
        await _db.SaveChangesAsync(cancellationToken);
        return _mapper.Map<TimesheetResponse>(timesheet);
    }

    private async Task EnsureValidPeriodAsync(DateTime periodStart, IEnumerable<DateTime> dates, CancellationToken cancellationToken) =>
        await _periodValidator.EnsureValidAsync(new TimesheetPeriodDates(periodStart, dates), cancellationToken);

    private async Task<Timesheet> RequireAsync(Guid retailId, DateTime periodStart, CancellationToken cancellationToken) =>
        await FindAsync(_db.Timesheets, retailId, periodStart, cancellationToken)
            ?? throw new KeyNotFoundException("Табель за указанный месяц не найден.");

    private static Task<Timesheet?> FindAsync(IQueryable<Timesheet> timesheets, Guid retailId, DateTime periodStart, CancellationToken cancellationToken) =>
        timesheets
            .Include(item => item.Lines)
            .ThenInclude(line => line.Days)
            .SingleOrDefaultAsync(item => item.RetailId == retailId && item.PeriodStart == periodStart.Date, cancellationToken);

    private void ReplaceLines(Timesheet timesheet, IReadOnlyCollection<SaveTimesheetLineRequest> lines)
    {
        foreach (var line in timesheet.Lines.Where(line => lines.All(source => source.EmployeeId != line.EmployeeId)).ToList())
        {
            timesheet.Lines.Remove(line);
        }

        foreach (var source in lines)
        {
            var line = timesheet.Lines.FirstOrDefault(item => item.EmployeeId == source.EmployeeId);
            if (line is null)
            {
                timesheet.AddLine(_mapper.Map<TimesheetLine>(source));
                continue;
            }

            _mapper.Map(source, line);
        }
    }

    private static void EnsureEditable(Timesheet timesheet)
    {
        if (timesheet.Status == TimesheetStatus.Approved)
        {
            throw new InvalidOperationException("Утверждённый табель нельзя изменять.");
        }
    }
}
