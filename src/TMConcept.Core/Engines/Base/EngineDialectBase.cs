using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// The common part of the engine dialects (S7, B21): no imports, no template variables, the readable text drawn by the app's page style,
/// no scene drawer and the shared browser.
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
}
