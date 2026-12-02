namespace TMConcept.Engines.AppOllama;

/// <summary>A link of a tar archive made after its files: where it goes, the file it names and the archive's own link text.</summary>
internal interface ITarLink
{
    /// <summary>Where the link goes.</summary>
    string Destination { get; }

    /// <summary>The file it names (inside the target folder).</summary>
    string Source { get; }

    /// <summary>The archive's own link text.</summary>
    string Text { get; }

    /// <summary>Whether it is a symbolic link (otherwise a hard link).</summary>
    bool Symbolic { get; }

    /// <summary>Whether it is left out (a link to a skipped file).</summary>
    bool Skipped { get; }
}
