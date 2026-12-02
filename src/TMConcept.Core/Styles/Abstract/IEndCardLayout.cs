namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="EndCardLayout"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IEndCardLayout
{
    /// <summary>The card fades in here.</summary>
    double StartSeconds { get; }

    /// <summary>The card stays until here (the end of the video).</summary>
    double EndSeconds { get; }

    /// <summary>The channel photo is shown (the profile has one).</summary>
    bool Photo { get; }

    /// <summary>Left edge of the round photo.</summary>
    int PhotoX { get; }

    /// <summary>Top edge of the round photo.</summary>
    int PhotoY { get; }

    /// <summary>Width and height of the round photo (even).</summary>
    int PhotoSize { get; }
}
