using MasterProgulov.Core.Models;

namespace MasterProgulov.StudentClient.Options;

public sealed class StudentClientOptions
{
    public const string SectionName = "StudentClient";

    public int TotalDays { get; set; } = 100;
    public int MinObservationDays { get; set; } = 6;
    public int DayDelayMilliseconds { get; set; } = 0;
    public Dictionary<Subject, string> Teachers { get; set; } = new();
}
