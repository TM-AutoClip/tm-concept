namespace TMConcept.Core.Concepts;

/// <summary>Where a batch's call stands in its run (0.1.88, big classes 3): its number, the run's batches and the concepts it asks for.</summary>
/// <param name="Batch">The batch's number, from 1.</param>
/// <param name="Batches">The batches of the run.</param>
/// <param name="Size">The concepts the batch asks for.</param>
public sealed record ConceptCallPlace(int Batch, int Batches, int Size) : IConceptCallPlace;
