using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptRequest
{
    /// <summary>See <see cref="ConceptRequest.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="ConceptRequest.Brief"/>.</summary>
    ConceptBrief Brief { get; }

    /// <summary>See <see cref="ConceptRequest.Model"/>.</summary>
    ResolvedModel Model { get; }

    /// <summary>See <see cref="ConceptRequest.LocalCheck"/>.</summary>
    bool LocalCheck { get; }

    /// <summary>See <see cref="ConceptRequest.Embedding"/>.</summary>
    ResolvedModel? Embedding { get; }

    /// <summary>See <see cref="ConceptRequest.Focus"/>.</summary>
    string Focus { get; }
}
