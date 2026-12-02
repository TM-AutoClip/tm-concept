using System.Globalization;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Videos;

/// <summary>
/// The work folder names of the video path (code layout 2: the same names the files had as text, so nothing on disk moves; a folder an
/// older version left is found and cleaned as before).
/// </summary>
public sealed class VideoWorkLayout(IAppPaths paths) : IVideoWorkLayout
{
    private const string Runs = "videos";
    private const string SceneImages = "scene-images";
    private const string ProjectName = "project";
    private const string PublicName = "public";
    private const string PreviewName = "preview";
    private const string QualityName = "quality";
    private const string SilentName = "silent.mp4";
    private const string PartialName = "video.partial.mp4";

    /// <inheritdoc />
    public string RunsRoot => Path.Combine(paths.WorkDirectory, Runs);

    /// <inheritdoc />
    public string SceneImagesRoot => Path.Combine(paths.WorkDirectory, SceneImages);

    /// <inheritdoc />
    public string ListenFolder => Path.Combine(paths.WorkDirectory, "listen");

    /// <inheritdoc />
    public string SampleFolder => Path.Combine(paths.WorkDirectory, "sample");

    /// <inheritdoc />
    public string SpeechCacheFolder => Path.Combine(paths.WorkDirectory, "speech-cache");

    /// <inheritdoc />
    public string VoicesFolder => Path.Combine(paths.WorkDirectory, "voices");

    /// <inheritdoc />
    public string RunFolder(Guid id) => Path.Combine(RunsRoot, id.ToString("N", CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public string SceneImageFolder(Guid conceptId) => Path.Combine(SceneImagesRoot, conceptId.ToString("N", CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public string Project(string work) => Path.Combine(work, ProjectName);

    /// <inheritdoc />
    public string PublicFolder(string project) => Path.Combine(project, PublicName);

    /// <inheritdoc />
    public string Preview(string work, string name) => Path.Combine(work, PreviewName, name);

    /// <inheritdoc />
    public string Quality(string work) => Path.Combine(work, QualityName);

    /// <inheritdoc />
    public string SilentVideo(string work) => Path.Combine(work, SilentName);

    /// <inheritdoc />
    public string PartialVideo(string work) => Path.Combine(work, PartialName);
}
