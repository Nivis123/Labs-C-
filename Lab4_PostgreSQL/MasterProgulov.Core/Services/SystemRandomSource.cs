using MasterProgulov.Core.Abstractions;

namespace MasterProgulov.Core.Services;

public sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;

    public SystemRandomSource() : this(Random.Shared)
    {
    }

    public SystemRandomSource(int seed) : this(new Random(seed))
    {
    }

    private SystemRandomSource(Random random)
    {
        _random = random;
    }

    public double NextDouble() => _random.NextDouble();

    public int Next(int exclusiveMax) => _random.Next(exclusiveMax);
}
