namespace TMConcept.Speech.Chatterbox;

/// <summary>Picks Chatterbox's next speech token from the language model's scores.</summary>
internal interface IChatterboxSampler
{
    /// <summary>Marks a token as said (for the repetition penalty).</summary>
    void Saw(long token);

    /// <summary>The next token.</summary>
    long Next(ReadOnlySpan<float> logits);
}
