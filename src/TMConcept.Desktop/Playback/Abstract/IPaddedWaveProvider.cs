using NAudio.Wave;

namespace TMConcept.Desktop.Playback;

/// <summary>
/// The sound the Windows device reads (code layout 4, 0.1.87): whole sample frames from the buffer, the rest filled with silence, both
/// recorded for the clock (<see cref="WaveOutAudioOutput"/>).
/// </summary>
public interface IPaddedWaveProvider : IWaveProvider
{
}
