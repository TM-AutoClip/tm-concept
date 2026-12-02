using TMConcept.Core.Hardware;

namespace TMConcept.Core.Music;

/// <summary>The contract of <see cref="LocalMusicSupport"/>: how the local music models fit this computer.</summary>
public interface ILocalMusicSupport
{
    /// <summary>The local music models on a computer with <paramref name="report"/>; <paramref name="linux"/> = a Linux computer.</summary>
    LocalMusicCard Of(GpuReport report, bool linux);
}
