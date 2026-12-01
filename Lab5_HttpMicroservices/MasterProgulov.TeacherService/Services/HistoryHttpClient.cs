using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MasterProgulov.Contracts.History;
using MasterProgulov.Core.Models;
using MasterProgulov.TeacherService.Abstractions;

namespace MasterProgulov.TeacherService.Services;

public sealed class HistoryHttpClient : IHistoryClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public HistoryHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> WasAskedYesterdayAsync(
        Guid sessionId,
        Subject subject,
        int currentDay,
        CancellationToken cancellationToken = default)
    {
        if (currentDay <= 1)
        {
            return false;
        }

        var url = $"api/history/sessions/{sessionId}/subjects/{subject}/yesterday?day={currentDay}";
        var response = await _httpClient.GetFromJsonAsync<YesterdayAskedResponse>(
            url,
            JsonOptions,
            cancellationToken);

        return response?.WasAsked
               ?? throw new InvalidOperationException($"Сервис Истории вернул пустой ответ по запросу {url}.");
    }

    public async Task RecordAskedAsync(
        Guid sessionId,
        int dayNumber,
        Subject subject,
        bool wasAsked,
        CancellationToken cancellationToken = default)
    {
        var payload = new RecordAskedRequest(sessionId, dayNumber, subject, wasAsked);
        using var response = await _httpClient.PostAsJsonAsync(
            "api/history/records",
            payload,
            JsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
