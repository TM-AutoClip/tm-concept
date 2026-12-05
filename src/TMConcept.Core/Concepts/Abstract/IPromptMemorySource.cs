using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>Reads a profile's past for the prompts (<see cref="PromptMemory"/>): its concepts and its AI-edit wishes, condensed locally.</summary>
public interface IPromptMemorySource
{
    /// <summary>The profile's past as the prompts send it.</summary>
    Task<PromptMemory> ReadAsync(Profile profile, CancellationToken cancellationToken);

    /// <summary>
    /// The profile's past as the prompts send it, its topic memory in <paramref name="format"/>, a direction the caller already fixed (plan
    /// 0.1.92 review: a concept run keeps the direction it writes in for every batch).
    /// </summary>
    Task<PromptMemory> ReadAsync(Profile profile, VideoFormat format, CancellationToken cancellationToken);
}
