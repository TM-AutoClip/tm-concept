namespace TMConcept.Engines.AppOllama;

/// <summary>Unpacks a <c>.tar.zst</c> (Ollama's Linux packages) with every entry kept inside the target folder.</summary>
public interface IZstdTarExtractor
{
    /// <summary>
    /// Unpacks <paramref name="archive"/> into <paramref name="targetFolder"/> (made when missing). An entry whose name
    /// <paramref name="skip"/> accepts (its name inside the archive, with <c>/</c>) is not written (a graphics backend this computer does not
    /// need); a link to a skipped file is skipped too.
    /// </summary>
    Task ExtractAsync(string archive, string targetFolder, CancellationToken cancellationToken, Func<string, bool>? skip = null);

    /// <summary>The full path of an entry inside <paramref name="root"/>; throws <see cref="InvalidDataException"/> when it would lie outside.</summary>
    string Inside(string root, string name);

    /// <summary>An entry name with <c>/</c> and without a leading <c>./</c>.</summary>
    string Normalized(string name);
}
