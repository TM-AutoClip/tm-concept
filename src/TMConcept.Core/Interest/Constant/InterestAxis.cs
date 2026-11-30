namespace TMConcept.Core.Interest;

/// <summary>
/// What a signal says something about (release 3, the developer's decision 1 of 29 Nov 2026): the topic (what the channel's videos are about)
/// or the style (how they are told: the concept type). The two are summed apart, so a liked telling never reads as a liked subject.
/// </summary>
public enum InterestAxis
{
    /// <summary>The subject: steers the topic suggestions.</summary>
    Topic = 0,

    /// <summary>The telling (concept type): steers the type the model picks when the user leaves it to the model.</summary>
    Style = 1,
}
