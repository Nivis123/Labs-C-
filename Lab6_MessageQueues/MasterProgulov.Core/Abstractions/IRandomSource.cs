namespace MasterProgulov.Core.Abstractions;

public interface IRandomSource
{
    double NextDouble();
    int Next(int exclusiveMax);
}
