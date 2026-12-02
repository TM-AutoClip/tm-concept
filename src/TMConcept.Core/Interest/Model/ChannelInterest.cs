namespace TMConcept.Core.Interest;

/// <summary>
/// A profile's weighted interest (release 3, report "concept-konu-istem-yatay" §3): <see cref="Themes"/> the liked topic themes with their
/// shares (they steer <see cref="SteerPercent"/> of the suggested topics; the other <see cref="ExplorePercent"/> stay new),
/// <see cref="LowThemes"/> the themes that scored below zero, and apart from the topic the liked and disliked tellings
/// (<see cref="Styles"/>, <see cref="LowStyles"/>: concept types) that steer the type the model picks. Empty lists = nothing to say (the
/// prompt lines are left out).
/// </summary>
public sealed record ChannelInterest(IReadOnlyList<InterestTheme> Themes, IReadOnlyList<InterestTheme> LowThemes, IReadOnlyList<StyleShare> Styles,
    IReadOnlyList<string> LowStyles, int ExplorePercent) : IChannelInterest
{
    /// <summary>No interest known (a new profile).</summary>
    public static ChannelInterest Empty { get; } = new([], [], [], [], 100);

    /// <summary>The share of the topics the themes steer.</summary>
    public int SteerPercent => 100 - ExplorePercent;
}
