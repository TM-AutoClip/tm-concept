using TMConcept.Core.Processes;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// The cleaning script's run without Python (music 5): it adds "run &lt;script&gt; &lt;in&gt; -> &lt;out&gt;" to <paramref name="steps"/>, writes
/// the <c>--out</c> file when <see cref="WritesCleaned"/>, prints <see cref="Lines"/> and ends with <see cref="ExitCode"/> and
/// <see cref="Output"/> as its last lines.
/// </summary>
internal sealed class FakeCleanScriptRunner(List<string> steps) : IProcessRunner
{
    /// <summary>Every run started.</summary>
    public List<ProcessStart> Starts { get; } = [];

    /// <summary>The exit code of every run.</summary>
    public int ExitCode { get; init; }

    /// <summary>The run's last lines (where a script's "TMC-E-…" failure line is).</summary>
    public string Output { get; init; } = string.Empty;

    /// <summary>Whether the run writes its cleaned file.</summary>
    public bool WritesCleaned { get; init; }

    /// <summary>The lines the run prints while it runs.</summary>
    public IReadOnlyList<string> Lines { get; init; } = [];

    /// <inheritdoc />
    public Task<ProcessResult> RunAsync(ProcessStart start, Action<string>? onLine, CancellationToken cancellationToken)
    {
        Starts.Add(start);
        var arguments = start.Arguments.ToList();
        var script = arguments[arguments.IndexOf("-I") + 1];
        var input = arguments[arguments.IndexOf("--in") + 1];
        var output = arguments[arguments.IndexOf("--out") + 1];
        steps.Add($"run {Path.GetFileName(script)} {Path.GetFileName(input)} -> {Path.GetFileName(output)}");
        foreach (var line in Lines)
        {
            onLine?.Invoke(line);
        }

        if (WritesCleaned)
        {
            File.WriteAllBytes(output, [5, 6, 7, 8]);
        }

        return Task.FromResult(new ProcessResult(ExitCode, Output));
    }
}
