using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptSourceRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptSourceRequest
{
    /// <summary>See <see cref="ConceptSourceRequest.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Brief"/>.</summary>
    ConceptBrief Brief { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Model"/>.</summary>
    CatalogModel Model { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Offset"/>.</summary>
    int Offset { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Size"/>.</summary>
    int Size { get; }

    /// <summary>See <see cref="ConceptSourceRequest.PromptTokens"/>.</summary>
    long PromptTokens { get; }

    /// <summary>See <see cref="ConceptSourceRequest.OutputTokens"/>.</summary>
    long OutputTokens { get; }

    /// <summary>See <see cref="ConceptSourceRequest.MaxOutputTokens"/>.</summary>
    int MaxOutputTokens { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Estimate"/>.</summary>
    bool Estimate { get; }

    /// <summary>See <see cref="ConceptSourceRequest.Used"/>.</summary>
    IReadOnlySet<Guid>? Used { get; }
}
