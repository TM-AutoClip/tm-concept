namespace TMConcept.Desktop.Catalog;

/// <summary>
/// The verdict of one <see cref="IModelFit"/> for a model on this computer (S3, B9): its colour, the words its entry gets after the base
/// label (" · this card cannot run it"), and the card it would run on for the catalog facts (<see cref="ModelFactLookup"/>).
/// </summary>
/// <param name="Verdict">Green, yellow, red or nothing to say.</param>
/// <param name="Note">The words added to the entry's label (empty = none), each part with its own leading separator.</param>
/// <param name="Card">The memory of the card it would run on (null: none or unknown).</param>
/// <param name="NoCard">No card it can use (the processor runs it).</param>
/// <param name="ProcessorChosen">The user chose the processor build (a card may be there).</param>
public sealed record ModelFitResult(ModelFitVerdict Verdict, string Note = "", long? Card = null, bool NoCard = false, bool ProcessorChosen = false) : IModelFitResult
{
    /// <summary>Nothing to say.</summary>
    public static ModelFitResult None { get; } = new(ModelFitVerdict.None);
}
