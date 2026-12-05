namespace TMConcept.Core.Profiles;

/// <summary>Limits of a profile (channel).</summary>
public static class ProfileLimits
{
    /// <summary>Longest channel name.</summary>
    public const int NameMax = 80;

    /// <summary>Longest channel content text.</summary>
    public const int ConceptTextMax = 6000;

    /// <summary>
    /// Below this many characters the profile editor warns that the channel content is short: it drives every concept and topic, and a
    /// line like "history channel" lets the model wander (the developer, 10 Nov 2026: "please write the channel content properly").
    /// </summary>
    public const int ConceptTextAdvised = 80;

    /// <summary>Shortest target video length (seconds).</summary>
    public const int SecondsMin = 15;

    /// <summary>
    /// Longest target video length of any frame (seconds): a long horizontal video of up to 15 minutes (release 4, the developer's decision 8
    /// of 29 Nov 2026). A frame's own limit is <see cref="Frames.IFrameShape.SecondsMax"/> (a tall video stays at <see cref="ShortSecondsMax"/>).
    /// </summary>
    public const int SecondsMax = 900;

    /// <summary>
    /// Longest short video (seconds): a tall video's limit (YouTube counts a vertical video up to three minutes as a Short) and the last length
    /// of a short video (<see cref="Lengths.ShortVideo"/>); a horizontal video past it is a long one (<see cref="Lengths.LongVideo"/>).
    /// </summary>
    public const int ShortSecondsMax = 180;

    /// <summary>
    /// The standard target length of a tall video (seconds; plan 0.1.90): a new profile's vertical length and the vertical length an older
    /// profile of the other direction gets (<see cref="Frames.IFrameShape.SecondsStandard"/> of the tall shape). A number, never a model.
    /// </summary>
    public const int VerticalSecondsStandard = 75;

    /// <summary>
    /// The standard target length of a wide video (seconds; plan 0.1.90): eight minutes, the shortest long video of release 4 (8-15 minutes);
    /// a new profile's horizontal length and the horizontal length an older vertical profile gets (<see cref="Frames.IFrameShape.SecondsStandard"/>
    /// of the wide shape). A number, never a model.
    /// </summary>
    public const int HorizontalSecondsStandard = 480;

    /// <summary>Slowest and fastest speech speed.</summary>
    public const double SpeedMin = 0.5;

    /// <summary>Fastest speech speed.</summary>
    public const double SpeedMax = 2.0;
}
