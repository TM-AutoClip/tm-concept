namespace TMConcept.Core.Processes;

/// <summary>The read side of <see cref="ProcessResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IProcessResult
{
    /// <summary>See <see cref="ProcessResult.ExitCode"/>.</summary>
    int ExitCode { get; }

    /// <summary>See <see cref="ProcessResult.LastLines"/>.</summary>
    string LastLines { get; }
}
