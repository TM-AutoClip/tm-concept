namespace TMConcept.Providers.OAuth;

/// <inheritdoc cref="IRedirectQuery" />
public sealed class RedirectQuery : IRedirectQuery
{
    /// <inheritdoc />
    public Dictionary<string, string> Read(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var mark = target.IndexOf('?', StringComparison.Ordinal);
        if (mark < 0)
        {
            return values;
        }

        foreach (var pair in target[(mark + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Uri.UnescapeDataString((equals >= 0 ? pair[..equals] : pair).Replace('+', ' '));
            var value = equals >= 0 ? Uri.UnescapeDataString(pair[(equals + 1)..].Replace('+', ' ')) : string.Empty;
            values.TryAdd(name, value);
        }

        return values;
    }
}
