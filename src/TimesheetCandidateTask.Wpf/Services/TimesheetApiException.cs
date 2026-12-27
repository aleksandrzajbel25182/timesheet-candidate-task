using System.Net;

namespace TimesheetCandidateTask.Wpf.Services;

public sealed class TimesheetApiException : Exception
{
    public TimesheetApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public HttpStatusCode StatusCode { get; }
}
