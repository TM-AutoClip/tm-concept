namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="IdeaBrief"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IIdeaBrief
{
    /// <summary>See <see cref="IdeaBrief.Idea"/>.</summary>
    string Idea { get; }

    /// <summary>See <see cref="IdeaBrief.Requested"/>.</summary>
    int Requested { get; }

    /// <summary>See <see cref="IdeaBrief.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="IdeaBrief.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }
}
