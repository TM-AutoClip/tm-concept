namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentDigestPlan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentDigestPlan
{
    /// <summary>See <see cref="DocumentDigestPlan.Documents"/>.</summary>
    int Documents { get; }

    /// <summary>See <see cref="DocumentDigestPlan.Pages"/>.</summary>
    int Pages { get; }

    /// <summary>See <see cref="DocumentDigestPlan.Passages"/>.</summary>
    int Passages { get; }

    /// <summary>See <see cref="DocumentDigestPlan.PassageTokens"/>.</summary>
    long PassageTokens { get; }

    /// <summary>See <see cref="DocumentDigestPlan.MapCalls"/>.</summary>
    int MapCalls { get; }

    /// <summary>See <see cref="DocumentDigestPlan.ReduceCalls"/>.</summary>
    int ReduceCalls { get; }

    /// <summary>See <see cref="DocumentDigestPlan.Notes"/>.</summary>
    int Notes { get; }

    /// <summary>See <see cref="DocumentDigestPlan.Estimate"/>.</summary>
    WorkEstimate Estimate { get; }

    /// <summary>Every model call before the concepts.</summary>
    int Calls { get; }
}
