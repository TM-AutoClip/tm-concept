namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="StepModelChoice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IStepModelChoice
{
    /// <summary>Step code.</summary>
    string Step { get; }

    /// <summary>The profile the choice belongs to (null only for a page's unsaved choice).</summary>
    Guid? ProfileId { get; }

    /// <summary>The direction the choice is kept for (plan 0.1.92).</summary>
    Profiles.VideoFormat Format { get; }

    /// <summary>Provider code (<see cref="ModelProviders.Local"/> for a model on this computer, <see cref="ModelProviders.Off"/> = off).</summary>
    string Provider { get; }

    /// <summary>Model id.</summary>
    string Model { get; }

    /// <summary>Key to use (null = the first key of the provider).</summary>
    Guid? KeyId { get; }

    /// <summary>Options as JSON (effort, most output tokens, engine, voice, speed).</summary>
    string OptionsJson { get; }
}
