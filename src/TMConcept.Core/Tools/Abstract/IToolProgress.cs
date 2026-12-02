namespace TMConcept.Core.Tools;

/// <summary>The read side of <see cref="ToolProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IToolProgress
{
    /// <summary>See <see cref="ToolProgress.Share"/>.</summary>
    double Share { get; }

    /// <summary>See <see cref="ToolProgress.Text"/>.</summary>
    string Text { get; }
}
