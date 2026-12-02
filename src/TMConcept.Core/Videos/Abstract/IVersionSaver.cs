namespace TMConcept.Core.Videos;

/// <summary>
/// H + I of a video run (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>): the subtitles, the mux,
/// the version folder (its steps, <see cref="IAssemblyStep"/>) and the record.
/// </summary>
public interface IVersionSaver
{
    /// <summary>Saves <paramref name="save"/> as a version: the mux, the version folder's files and the record with its cost lines and warnings.</summary>
    Task<VideoRecord> SaveAsync(VersionSave save, IVideoStepProgress steps, CancellationToken cancellationToken);
}
