using MasterProgulov.Core.Abstractions;

namespace MasterProgulov.Core.Services;

public sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;
    private readonly object _sync = new();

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

    public double NextDouble()
    {
        lock (_sync)
        {
            return _random.NextDouble();
        }
    }

    public int Next(int exclusiveMax)
    {
        lock (_sync)
        {
            return _random.Next(exclusiveMax);
        }
    }
}
