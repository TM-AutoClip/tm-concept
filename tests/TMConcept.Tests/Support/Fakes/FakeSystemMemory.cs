using TMConcept.Core.Hardware;

namespace TMConcept.Tests.Fakes;

/// <summary>Free main memory from the test (null: unknown, as a system that cannot say).</summary>
internal sealed class FakeSystemMemory(long? bytes) : ISystemMemory
{
    public long? AvailableBytes() => bytes;
}
