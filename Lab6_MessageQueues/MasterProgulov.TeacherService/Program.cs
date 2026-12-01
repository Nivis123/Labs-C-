using System.Text.Json.Serialization;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Services;
using MasterProgulov.Messaging.Abstractions;
using MasterProgulov.Messaging.Options;
using MasterProgulov.Messaging.Services;
using MasterProgulov.TeacherService.Abstractions;
using MasterProgulov.TeacherService.Options;
using MasterProgulov.TeacherService.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<TeacherServiceOptions>(
    builder.Configuration.GetSection(TeacherServiceOptions.SectionName));
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<IRandomSource>(sp =>
{
    var options = sp.GetRequiredService<IOptions<TeacherServiceOptions>>().Value;
    return options.Seed.HasValue
        ? new SystemRandomSource(options.Seed.Value)
        : new SystemRandomSource();
});

builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
builder.Services.AddSingleton<IHistoryEventPublisher, RabbitMqHistoryEventPublisher>();
builder.Services.AddSingleton<ITeacherRuleProvider, TeacherRuleProvider>();
builder.Services.AddScoped<ILessonProcessor, LessonProcessor>();

builder.Services.AddHttpClient<IHistoryClient, HistoryHttpClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<TeacherServiceOptions>>().Value;
    client.BaseAddress = new Uri(options.HistoryServiceUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(40);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", (IOptions<TeacherServiceOptions> opts) =>
    Results.Ok(new { status = "Healthy", service = "TeacherService (Queue Publisher)", subject = opts.Value.Subject.ToString() }));

app.MapControllers();

app.Run();

public partial class Program;
