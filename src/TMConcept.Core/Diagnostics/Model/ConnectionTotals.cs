namespace TMConcept.Core.Diagnostics;

/// <summary>
/// Database connections opened (<paramref name="Count"/>) and the time opening them took (<paramref name="Opening"/>), and the time writes
/// waited for the file's one-writer gate (<paramref name="WriterWait"/>, 0.1.80 Ö2: whether a write, such as an approval, waited for
/// another one).
/// </summary>
public readonly record struct ConnectionTotals(long Count, TimeSpan Opening, TimeSpan WriterWait = default)
{
    /// <summary>The connections of <paramref name="after"/> that <paramref name="before"/> did not have yet.</summary>
    public static ConnectionTotals operator -(ConnectionTotals after, ConnectionTotals before) =>
        new(after.Count - before.Count, after.Opening - before.Opening, after.WriterWait - before.WriterWait);

    /// <summary>The same as the minus operator.</summary>
    public static ConnectionTotals Subtract(ConnectionTotals after, ConnectionTotals before) => after - before;
}
