namespace TMConcept.Providers.GoogleAuth;

/// <summary>The disk part of reading a client file: its size is checked before it is read; the text is the subclass's to read.</summary>
public abstract class GoogleOAuthClientFileBase : IGoogleOAuthClientFile
{
    /// <summary>The largest client file read (a real one is about 400 bytes).</summary>
    public const int MaxBytes = 64 * 1024;

    /// <inheritdoc />
    public abstract GoogleOAuthClient Parse(string json);

    /// <inheritdoc />
    public async Task<GoogleOAuthClient> ReadAsync(string path, CancellationToken cancellationToken)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is 0 or > MaxBytes)
        {
            throw new GoogleSignInException("The client file is empty or too large.") { Code = "file.kind" };
        }

        return Parse(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));
    }
}
