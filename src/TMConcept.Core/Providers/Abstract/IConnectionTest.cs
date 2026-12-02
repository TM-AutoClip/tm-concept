namespace TMConcept.Core.Providers;

/// <summary>The read side of <see cref="ConnectionTest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IConnectionTest
{
    /// <summary>See <see cref="ConnectionTest.Ok"/>.</summary>
    bool Ok { get; }

    /// <summary>See <see cref="ConnectionTest.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="ConnectionTest.Detail"/>.</summary>
    string Detail { get; }
}
