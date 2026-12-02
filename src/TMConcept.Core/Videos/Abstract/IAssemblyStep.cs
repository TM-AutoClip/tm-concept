namespace TMConcept.Core.Videos;

/// <summary>
/// One step of a version folder after the mux (0.1.88, big classes 3: the parts of the former <c>VideoAssembler.SaveAsync</c>): the steps run
/// in the order they are registered (the order of the work: subtitles, narration text, sources, music, input, video, motion check, subtitle
/// check, quality report, thumbnail), each writes its files into <see cref="IVersionAssembly.Folder"/>. A new file of the version folder is a
/// new step registered in its place.
/// </summary>
public interface IAssemblyStep
{
    /// <summary>Runs the step on <paramref name="assembly"/>.</summary>
    Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken);
}
