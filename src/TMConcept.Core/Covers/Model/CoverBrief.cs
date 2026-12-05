namespace TMConcept.Core.Covers;

/// <summary>
/// What the cover's words and picture are written from (plan 0.1.93): the video (its cost lines), the concept's title and topic, the
/// narration as spoken, the language of the video (the hook is written in it) and the picture shape's composition line
/// (<see cref="Frames.IFrameShape.ImageLine"/>).
/// </summary>
public sealed record CoverBrief(Guid VideoId, string Title, string Topic, string Narration, string Language, string Frame) : ICoverBrief;
