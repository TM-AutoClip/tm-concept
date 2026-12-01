namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A static class that no list names: the static rule must catch it.</summary>
public static class UnlistedStaticSample
{
    /// <summary>A helper.</summary>
    public static int Twice(int value) => value * 2;
}
