using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// The common part of the engine dialects (S7, B21): no imports, no template variables, the readable text drawn by the app's page style,
/// no scene drawer, the shared browser, no templates that show the images and no drawing by time.
/// </summary>
public abstract class EngineDialectBase : IEngineDialect
{
    /// <inheritdoc />
    public abstract EngineKind Kind { get; }

    /// <inheritdoc />
    public virtual IReadOnlyList<string> AllowedImports { get; } = [];

    /// <inheritdoc />
    public abstract Regex RequiredExport { get; }

    /// <inheritdoc />
    public abstract string RequiredExportDescription { get; }

    /// <inheritdoc />
    public abstract string ImageUseHint { get; }

    /// <inheritdoc />
    public abstract string HelperPrompt { get; }

    /// <inheritdoc />
    public virtual string ColourVariables => string.Empty;

    /// <inheritdoc />
    public virtual string FontVariable => string.Empty;

    /// <inheritdoc />
    public virtual string ReadableTextLine =>
        "- Readable text: the app gives every text an outline and shadow in the colour opposite to the text; never set text-shadow yourself.\n";

    /// <inheritdoc />
    public virtual bool SupportsAppDrawer => false;

    /// <inheritdoc />
    public virtual bool UsesSharedBrowser => true;

    /// <inheritdoc />
    public abstract long PackageBytes { get; }

    /// <inheritdoc />
    public abstract bool ShowsPicture(string code);

    /// <inheritdoc />
    public virtual string ImageFolder => string.Empty;

    /// <inheritdoc />
    public virtual IReadOnlyList<EngineKind> RendersWith { get; } = [];

    /// <inheritdoc />
    public virtual bool ShowsImagesItself(string code) => false;

    /// <inheritdoc />
    /// <remarks>An engine without templates has only free code.</remarks>
    public virtual bool FollowsMode(string code, EngineCodeMode mode) => true;

    /// <inheritdoc />
    public virtual string ModeDescription(EngineCodeMode mode) => RequiredExportDescription;

    /// <inheritdoc />
    public virtual bool DrawsByTime(string code) => false;

    /// <inheritdoc />
    public void PlaceImage(string project, string file, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(project);
        ArgumentException.ThrowIfNullOrEmpty(file);
        ArgumentException.ThrowIfNullOrEmpty(name);
        Directory.CreateDirectory(project);
        var root = Path.Combine(project, name);
        if (!SamePath(file, root))
        {
            File.Copy(file, root, overwrite: true);
        }

        if (ImageFolder.Length == 0)
        {
            return;
        }

        var folder = Path.Combine(project, ImageFolder);
        Directory.CreateDirectory(folder);
        File.Copy(file, Path.Combine(folder, name), overwrite: true);
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
