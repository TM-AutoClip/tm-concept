namespace TMConcept.Core.Music;

/// <summary>What <see cref="IMusicRequestComposer"/> made of a form (music 3): the request, the composed prompt and the plan's estimate.</summary>
/// <param name="Request">The request the piece is made with (the caller adds its progress and setting values).</param>
/// <param name="Prompt">What the model was composed into.</param>
/// <param name="Estimate">The length really asked and its price.</param>
public sealed record ComposedMusic(MusicGenerationRequest Request, IMusicPrompt Prompt, MusicEstimate Estimate) : IComposedMusic;
