using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Services;
using MasterProgulov.StudentClient.Abstractions;
using MasterProgulov.StudentClient.Options;
using MasterProgulov.StudentClient.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<StudentClientOptions>(
    builder.Configuration.GetSection(StudentClientOptions.SectionName));

builder.Services.AddHttpClient(nameof(TeacherHttpClient), client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});

builder.Services.AddSingleton<IStudentStrategy>(sp =>
{
    var options = sp.GetRequiredService<IOptions<StudentClientOptions>>().Value;
    return new ObservationalStudentStrategy(options.MinObservationDays);
});

builder.Services.AddSingleton<ITeacherClient, TeacherHttpClient>();
builder.Services.AddSingleton<StudentSemesterRunner>();
builder.Services.AddHostedService<StudentHostedService>();

using var host = builder.Build();
await host.RunAsync();
