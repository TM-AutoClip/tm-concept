namespace TMConcept.Core.Profiles;

/// <summary>
/// Where a profile's choice is kept (plan 0.1.92): the profile and the direction. The step models (<see cref="Models.IStepModelStore"/>) and
/// the video page's choices (<see cref="IProfileChoiceStore{T}"/>: template, look, music and reference) are kept per direction, so a vertical
/// and a horizontal video of one channel may use different voices, image models and templates. Built only by <see cref="IChoiceScopes"/>
/// (from the job's direction or the direction chosen on the page), never from the profile's fields.
/// </summary>
public readonly record struct ChoiceScope(Guid ProfileId, VideoFormat Format);
