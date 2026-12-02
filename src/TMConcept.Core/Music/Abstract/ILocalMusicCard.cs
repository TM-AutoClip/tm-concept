using TMConcept.Core.Hardware;
using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="LocalMusicCard"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ILocalMusicCard
{
    /// <summary>An NVIDIA card is there.</summary>
    bool Nvidia { get; }

    /// <summary>The computer runs Linux (the model is not verified there).</summary>
    bool Linux { get; }

    /// <summary>The memory class of the largest NVIDIA card (28 Nov 2026, more local music models with card classes of their own: <see cref="TooBig"/>); <see cref="VramTier.None"/> without one or when its memory is unknown.</summary>
    VramTier Tier { get; }

    /// <summary>The option carries "(NVIDIA only)" and, once chosen, the yellow "this card is not supported" warning.</summary>
    bool NvidiaOnly { get; }
}
