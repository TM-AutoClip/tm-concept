using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// One cover to make from the step choices and write into a saved video's record (plan 0.1.94, <see cref="ICoverProduction"/>): the version
/// (<see cref="Video"/>: its id, folder and picture size), the cover text and cover image choices of its direction, what the cover is
/// written from (the concept's title and topic, the narration, the video's language), where its progress and money are reported, and what
/// the record keeps when no cover is made: coverless and <see cref="CoverState.Failed"/> for a new video, the old cover for "make it again".
/// </summary>
public sealed record CoverOrder(VideoRecord Video, StepModelChoice? Text, StepModelChoice? Image, string Title, string Topic, string Narration,
    string Language, IVideoStepProgress Steps, string KeptPath, CoverState KeptState) : ICoverOrder;
