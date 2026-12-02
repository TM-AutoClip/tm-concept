namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="ChannelInterest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChannelInterest
{
    /// <summary>See <see cref="ChannelInterest.Themes"/>.</summary>
    IReadOnlyList<InterestTheme> Themes { get; }

    /// <summary>See <see cref="ChannelInterest.LowThemes"/>.</summary>
    IReadOnlyList<InterestTheme> LowThemes { get; }

    /// <summary>See <see cref="ChannelInterest.Styles"/>.</summary>
    IReadOnlyList<StyleShare> Styles { get; }

    /// <summary>See <see cref="ChannelInterest.LowStyles"/>.</summary>
    IReadOnlyList<string> LowStyles { get; }

    /// <summary>See <see cref="ChannelInterest.ExplorePercent"/>.</summary>
    int ExplorePercent { get; }

    /// <summary>The share of the topics the themes steer.</summary>
    int SteerPercent { get; }
}
