using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// What the "Suggest topics" prompt is built from: the channel, the interface language the topics are written in (the user reads and ticks
/// them), the chosen focus line, the profile's past, the newest suggestions that were shown but not picked (they may come again) and how many
/// to suggest. The extra request is not sent (0.1.12): it used to pull topics outside the channel's scope. <see cref="Guide"/> (0.1.72): the
/// content kind's lines and the model's prompt mode (null = none). <see cref="Interest"/> (release 3): the channel's weighted interest (null = none).
/// </summary>
public sealed record TopicPromptInput(Profile Profile, string Language, string Focus, PromptMemory Memory, IReadOnlyList<string> RecentlyShown,
    int Count, PromptStyles.PromptGuide? Guide = null, Interest.ChannelInterest? Interest = null) : ITopicPromptInput;
