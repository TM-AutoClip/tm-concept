namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ChannelProfileDraft"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IChannelProfileDraft
{
    /// <summary>See <see cref="ChannelProfileDraft.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ChannelProfileDraft.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="ChannelProfileDraft.Vertical"/>.</summary>
    bool Vertical { get; }

    /// <summary>See <see cref="ChannelProfileDraft.TargetSeconds"/>.</summary>
    int TargetSeconds { get; }

    /// <summary>See <see cref="ChannelProfileDraft.ConceptText"/>.</summary>
    string ConceptText { get; }

    /// <summary>See <see cref="ChannelProfileDraft.PhotoFile"/>.</summary>
    string? PhotoFile { get; }
}
