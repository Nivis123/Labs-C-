namespace MasterProgulov.ConsoleApp.Services;

public enum LaunchMode
{
    Exit = 0,
    NewSemester = 1,
    ResumeSemester = 2
}

public sealed record LaunchSelection(LaunchMode Mode, Guid? SessionId = null);
