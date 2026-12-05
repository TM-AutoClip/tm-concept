namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="AccountModelRefresh"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAccountModelRefresh
{
    /// <summary>See <see cref="AccountModelRefresh.Ok"/>.</summary>
    bool Ok { get; }

    /// <summary>See <see cref="AccountModelRefresh.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="AccountModelRefresh.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="AccountModelRefresh.Kept"/>.</summary>
    bool Kept { get; }
}
