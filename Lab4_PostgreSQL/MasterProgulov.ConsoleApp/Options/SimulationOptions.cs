namespace MasterProgulov.ConsoleApp.Options;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";

    public int TargetDays { get; init; } = 100;
    public int DayDelayMs { get; init; } = 1000;
    public int MinObservationDays { get; init; } = 6;
}
