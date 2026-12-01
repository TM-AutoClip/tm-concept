using System.Globalization;
using System.Text;
using TMConcept.Core.Security;

namespace TMConcept.Core.Diagnostics;

/// <summary>
/// The rules of <see cref="IFailedAnswerLog"/>: the kept text is a short header (the work, the time, the answer's length) and the answer
/// masked (<see cref="Mask"/>: keys and tokens at least, <see cref="Redactor"/>) and cut to <see cref="FailedAnswerRules.MaxBytes"/>; then
/// only the newest <see cref="FailedAnswerRules.MaxCount"/> within <see cref="FailedAnswerRules.KeepDays"/> days stay. Where they are kept is
/// the subclass's.
/// </summary>
public abstract class FailedAnswerLogBase(TimeProvider clock) : IFailedAnswerLog
{
    /// <inheritdoc />
    public void Keep(string what, string answer)
    {
        var now = clock.GetUtcNow();
        var text = new StringBuilder()
            .Append("Work: ").Append(Mask(what ?? string.Empty)).Append('\n')
            .Append("Time (UTC): ").Append(now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n')
            .Append("Answer length: ").Append((answer ?? string.Empty).Length.ToString(CultureInfo.InvariantCulture)).Append(" characters\n\n")
            .Append(Redactor.Cut(Mask(answer ?? string.Empty), FailedAnswerRules.MaxBytes))
            .ToString();
        Store(now, text);
        Prune(now);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Files()
    {
        var now = clock.GetUtcNow();
        return Kept().Where(k => Within(k.At, now)).OrderBy(k => k.At).TakeLast(FailedAnswerRules.MaxCount).Select(k => k.File).ToList();
    }

    /// <summary>The text with secrets (and, where the subclass knows them, the user's folders and names) masked.</summary>
    protected virtual string Mask(string text) => Redactor.Redact(text);

    /// <summary>Keeps one answer's text made at <paramref name="at"/>; never throws.</summary>
    protected abstract void Store(DateTimeOffset at, string text);

    /// <summary>Every kept answer with the time it was kept.</summary>
    protected abstract IReadOnlyList<(string File, DateTimeOffset At)> Kept();

    /// <summary>Deletes one kept answer for good; never throws.</summary>
    protected abstract void Delete(string file);

    private static bool Within(DateTimeOffset at, DateTimeOffset now) => at >= now.AddDays(-FailedAnswerRules.KeepDays);

    /// <summary>Deletes the answers past their age, then the oldest beyond the count.</summary>
    private void Prune(DateTimeOffset now)
    {
        var kept = Kept().OrderBy(k => k.At).ToList();
        var old = kept.Where(k => !Within(k.At, now)).ToList();
        var young = kept.Where(k => Within(k.At, now)).ToList();
        foreach (var file in old.Concat(young.Take(Math.Max(0, young.Count - FailedAnswerRules.MaxCount))))
        {
            Delete(file.File);
        }
    }
}
