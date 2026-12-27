using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using TimesheetCandidateTask.Contracts;

namespace TimesheetCandidateTask.Wpf.Services;

public sealed class TimesheetApiClient : ITimesheetApiClient
{
    private readonly HttpClient _http;

    public TimesheetApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<TimesheetResponse?> GetAsync(Guid retailId, DateTime periodStart, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync($"api/timesheets?retailId={retailId}&periodStart={periodStart:yyyy-MM-dd}", cancellationToken);
        return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync(response, cancellationToken);
    }

    public Task<TimesheetResponse> SaveAsync(SaveTimesheetRequest request, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Put, "api/timesheets", request, cancellationToken);

    public Task<TimesheetResponse> AddLineAsync(Guid retailId, DateTime periodStart, AddTimesheetLineRequest request, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, LinesRoute(retailId, periodStart), request, cancellationToken);

    public Task<TimesheetResponse> UpdateCommentAsync(Guid retailId, DateTime periodStart, int lineId, UpdateDayCommentRequest request, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Put, $"{LinesRoute(retailId, periodStart)}/{lineId}/comment", request, cancellationToken);

    private static string LinesRoute(Guid retailId, DateTime periodStart) =>
        $"api/timesheets/{retailId}/{periodStart:yyyy-MM-dd}/lines";

    private async Task<TimesheetResponse> SendAsync(HttpMethod method, string route, object payload, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, route) { Content = JsonContent.Create(payload) };
        using var response = await _http.SendAsync(request, cancellationToken);
        return await ReadAsync(response, cancellationToken);
    }

    private static async Task<TimesheetResponse> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<TimesheetResponse>(cancellationToken: cancellationToken)
                ?? throw new TimesheetApiException(response.StatusCode, "API вернул пустой ответ.");
        }

        var fallback = $"API вернул код {(int)response.StatusCode} ({response.ReasonPhrase}).";
        string message;
        try
        {
            message = (await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken: cancellationToken))?.Error ?? fallback;
        }
        catch (JsonException)
        {
            message = fallback;
        }

        throw new TimesheetApiException(response.StatusCode, message);
    }
}
