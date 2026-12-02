namespace TMConcept.Core.Music;

/// <summary>The fixed facts of one composed piece (<see cref="ScorePlan"/>; code layout: the composer reads the plan through this contract).</summary>
public interface IScorePlan
{
    /// <summary>The scale (semitones above the root).</summary>
    IReadOnlyList<int> Scale { get; }

    /// <summary>The key's root (pitch class 0–11).</summary>
    int Key { get; }

    /// <summary>How many bars.</summary>
    int Bars { get; }

    /// <summary>The mood's velocity.</summary>
    int Velocity { get; }

    /// <summary>The mood's energy.</summary>
    double Energy { get; }

    /// <summary>Whether <paramref name="bar"/> is one of the intro's bars.</summary>
    bool Intro(int bar);

    /// <summary>Whether <paramref name="bar"/> is the last one.</summary>
    bool Last(int bar);

    /// <summary>The section of <paramref name="bar"/>.</summary>
    int Section(int bar);

    /// <summary>The scale degree of a bar's chord.</summary>
    int Degree(int bar);

    /// <summary>The pitch classes of a bar's chord (root, third, fifth).</summary>
    IReadOnlyList<int> Chord(int bar);
}
