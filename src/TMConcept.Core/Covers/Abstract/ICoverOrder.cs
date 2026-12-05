using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>The read side of <see cref="CoverOrder"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICoverOrder
{
    /// <summary>See <see cref="CoverOrder.Video"/>.</summary>
    VideoRecord Video { get; }

    /// <summary>See <see cref="CoverOrder.Text"/>.</summary>
    StepModelChoice? Text { get; }

    /// <summary>See <see cref="CoverOrder.Image"/>.</summary>
    StepModelChoice? Image { get; }

    /// <summary>See <see cref="CoverOrder.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="CoverOrder.Topic"/>.</summary>
    string Topic { get; }

    /// <summary>See <see cref="CoverOrder.Narration"/>.</summary>
    string Narration { get; }

    /// <summary>See <see cref="CoverOrder.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="CoverOrder.Steps"/>.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>See <see cref="CoverOrder.KeptPath"/>.</summary>
    string KeptPath { get; }

    /// <summary>See <see cref="CoverOrder.KeptState"/>.</summary>
    CoverState KeptState { get; }
}
