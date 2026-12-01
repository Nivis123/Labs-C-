using System.Text.Json.Serialization;
using MasterProgulov.HistoryService.Abstractions;
using MasterProgulov.HistoryService.Options;
using MasterProgulov.HistoryService.Services;
using MasterProgulov.Messaging.Abstractions;
using MasterProgulov.Messaging.Options;
using MasterProgulov.Messaging.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<HistoryServiceOptions>(
    builder.Configuration.GetSection(HistoryServiceOptions.SectionName));
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<IHistoryBarrierStore, InMemoryHistoryBarrierStore>();
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
builder.Services.AddHostedService<RabbitMqHistoryConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "HistoryService (Queue Consumer)" }));
app.MapControllers();

app.Run();

public partial class Program;
