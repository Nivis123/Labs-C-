using MasterProgulov.Core.Abstractions;

namespace MasterProgulov.Tests.Fakes;

public sealed class SequenceRandomSource : IRandomSource
{
    private readonly Queue<double> _doubles;
    private readonly Queue<int> _ints;

    public SequenceRandomSource(IEnumerable<double>? doubles = null, IEnumerable<int>? ints = null)
    {
        _doubles = new Queue<double>(doubles ?? Array.Empty<double>());
        _ints = new Queue<int>(ints ?? Array.Empty<int>());
    }

    public double NextDouble() => _doubles.Count > 0 ? _doubles.Dequeue() : 0.99;

    public int Next(int exclusiveMax) => _ints.Count > 0 ? _ints.Dequeue() % exclusiveMax : 0;
}
