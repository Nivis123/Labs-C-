using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Models;
using MasterProgulov.StudentClient.Abstractions;
using MasterProgulov.StudentClient.Options;
using Microsoft.Extensions.Options;

namespace MasterProgulov.StudentClient.Services;

public sealed class TeacherHttpClient : ITeacherClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly StudentClientOptions _options;

    public TeacherHttpClient(
        IHttpClientFactory httpClientFactory,
        IOptions<StudentClientOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public async Task<LessonAttendResponse> AttendLessonAsync(
        Subject subject,
        LessonAttendRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Teachers.TryGetValue(subject, out var baseUrl) || string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException($"Не настроен URL для преподавателя по предмету {subject}.");
        }

        var client = _httpClientFactory.CreateClient(nameof(TeacherHttpClient));
        var endpoint = $"{baseUrl.TrimEnd('/')}/api/lesson/attend";

        using var httpResponse = await client.PostAsJsonAsync(endpoint, request, JsonOptions, cancellationToken);
        httpResponse.EnsureSuccessStatusCode();

        var result = await httpResponse.Content.ReadFromJsonAsync<LessonAttendResponse>(JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException($"Преподаватель {subject} вернул пустой ответ.");
    }
}
