namespace TMConcept.Core.Lengths;

/// <summary>The video lengths from DI (release 4): the one of a target length.</summary>
public interface IVideoLengthCatalog
{
    /// <summary>
    /// The length of a <paramref name="seconds"/> target (the registered length with the latest <see cref="IVideoLength.FromSeconds"/> that
    /// <paramref name="seconds"/> reaches; below every start, the shortest).
    /// </summary>
    IVideoLength Of(int seconds);
}
