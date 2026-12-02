namespace TMConcept.Speech.Chatterbox;

/// <summary>Turns text into Chatterbox's text tokens.</summary>
internal interface IChatterboxTokenizer
{
    /// <summary>The tokens of <paramref name="text"/> in <paramref name="language"/>.</summary>
    long[] Encode(string text, string language);
}
