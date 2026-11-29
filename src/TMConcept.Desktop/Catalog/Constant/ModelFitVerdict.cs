namespace TMConcept.Desktop.Catalog;

/// <summary>How well a model fits this computer (S3, B9): the colour of its entry before its licence is counted.</summary>
public enum ModelFitVerdict
{
    /// <summary>Nothing to say (an online model, a model that needs no card, or the page did not look at the card).</summary>
    None = 0,

    /// <summary>Green: this card runs it.</summary>
    Ok = 1,

    /// <summary>Yellow: it runs, slowly or tightly (the processor, the card's memory unknown, exactly the card's class).</summary>
    Warning = 2,

    /// <summary>Red: this computer cannot run it (still offered: rule 19).</summary>
    Error = 3,
}
