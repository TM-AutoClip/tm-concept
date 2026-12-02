using System.Text;

namespace TMConcept.Core.Music;

/// <summary>
/// Writes a score as a Standard MIDI File (code layout 2: a service from DI; was a static class).
/// </summary>
public interface IMidiWriter
{
    /// <summary>The bytes of the MIDI file of <paramref name="score"/>.</summary>
    byte[] Write(MusicScore score);

    /// <summary>A number as a MIDI variable-length quantity (seven bits a byte, the high bit set on every byte but the last).</summary>
    byte[] VariableLength(int value);
}
