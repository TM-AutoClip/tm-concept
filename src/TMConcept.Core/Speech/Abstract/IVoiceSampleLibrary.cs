using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Speech;

/// <summary>The contract of <see cref="VoiceSampleLibrary"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IVoiceSampleLibrary
{
    /// <summary>The samples as last read (oldest first).</summary>
    IReadOnlyList<VoiceSampleInfo> Samples { get; }

    /// <summary>Components adding a sample needs (ffmpeg).</summary>
    IReadOnlyList<string> RequiredComponents { get; }

    /// <summary>Reads the list again.</summary>
    Task RefreshAsync(CancellationToken cancellationToken);

    /// <summary>Adds a recording as a sample named <paramref name="name"/> (ffmpeg must be installed: <see cref="RequiredComponents"/>).</summary>
    Task<VoiceSampleImport> ImportAsync(string file, string name, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a sample (a voice choice that names it falls back to another voice when the page is shown again) with what was made from it
    /// (0.1.28): the cached narration spoken with it (<see cref="SpeechService.VoiceTag"/>), before the record. A cached file that cannot be
    /// deleted (in use) throws the <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> for the caller to show: the sample
    /// stays and a second try finishes it. The listen file of the settings page (it may hold another sample, and the system player may hold
    /// it open) is removed only when it can be: a failure is logged, and the work folder is cleaned at the next start anyway.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The samples as the voices of a voice that copies a voice ("My voice (12 s)").</summary>
    IReadOnlyList<SpeechVoice> Voices();

    /// <summary>
    /// Writes the sample <paramref name="voice"/> names to a work file for one request of <paramref name="engine"/> (the caller deletes it with
    /// <see cref="Delete"/>); a <see cref="SpeechException"/> (code "voice") when the voice names no sample or the sample is gone.
    /// </summary>
    Task<string> WriteForAsync(string voice, string engine, CancellationToken cancellationToken);

    /// <summary>
    /// Writes a sample to a work file for one speech request and returns its path (the caller deletes it with <see cref="Delete"/>); a
    /// <see cref="SpeechException"/> (code "voice") when the sample is gone.
    /// </summary>
    Task<string> WriteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Removes a work file of a sample (a failure to remove it is logged; the work folder is cleaned later anyway).</summary>
    void Delete(string file);
}
