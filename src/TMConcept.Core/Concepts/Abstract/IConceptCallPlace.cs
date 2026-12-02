namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptCallPlace"/>.</summary>
public interface IConceptCallPlace
{
    /// <summary>The batch's number, from 1.</summary>
    int Batch { get; }

    /// <summary>The batches of the run.</summary>
    int Batches { get; }

    /// <summary>The concepts the batch asks for.</summary>
    int Size { get; }
}
