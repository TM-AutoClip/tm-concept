namespace TMConcept.Core.Interest;

/// <summary>The weights, the half-life and the exploration share of the weighted interest (release 3): the only place they are read from.</summary>
public interface IInterestSettingsProvider
{
    /// <summary>The settings in force.</summary>
    InterestSettings Current { get; }
}
