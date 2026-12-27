using TimesheetCandidateTask.Contracts;

namespace TimesheetCandidateTask.Wpf.Services;

public interface ITimesheetApiClient
{
    Task<TimesheetResponse?> GetAsync(Guid retailId, DateTime periodStart, CancellationToken cancellationToken);

    Task<TimesheetResponse> SaveAsync(SaveTimesheetRequest request, CancellationToken cancellationToken);

    Task<TimesheetResponse> AddLineAsync(Guid retailId, DateTime periodStart, AddTimesheetLineRequest request, CancellationToken cancellationToken);

    Task<TimesheetResponse> UpdateCommentAsync(Guid retailId, DateTime periodStart, int lineId, UpdateDayCommentRequest request, CancellationToken cancellationToken);
}
