using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>
/// A pinned single-file download from huggingface.co (a weights file, not an archive): <paramref name="File"/> in the repository
/// <paramref name="Repository"/> at the commit <paramref name="Commit"/> (40 hex characters, never a branch: a file uploaded again on
/// <c>main</c> would fail its SHA-256 for good), with its SHA-256 and size. A commit that is not 40 lower-case hex characters is refused when
/// the value is made (0.1.84: a value with its download instead of the static <c>HuggingFaceFile.Pinned</c>; the same checks and the same
/// <see cref="ToolArchive"/>).
/// </summary>
public sealed record HuggingFaceFile(string Repository, string Commit, string File, string Sha256, long Bytes) : IHuggingFaceFile
{
    /// <inheritdoc />
    public ToolArchive Archive { get; } = Download(Repository, Commit, File, Sha256, Bytes);

    private static ToolArchive Download(string repository, string commit, string file, string sha256, long bytes)
    {
        ArgumentException.ThrowIfNullOrEmpty(repository);
        ArgumentException.ThrowIfNullOrEmpty(file);
        if (commit is not { Length: 40 } || !commit.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException("A Hugging Face file is pinned to a commit (40 lower-case hex characters), not to " + commit, nameof(commit));
        }

        var name = file[(file.LastIndexOf('/') + 1)..];
        return new ToolArchive(ToolKind.ImageWeights, "1", "any", new Uri("https://huggingface.co/" + repository + "/resolve/" + commit + "/" + file), sha256,
            string.Empty, name, bytes);
    }
}
