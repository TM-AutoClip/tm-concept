namespace TMConcept.Speech.Speech;

/// <summary>The extra JSON of Pocket TTS.</summary>
internal interface ISpeechWorkerPocketExtra
{
    /// <summary>The longest voice sample used, in seconds.</summary>
    float MaxReferenceSeconds { get; }

    /// <summary>The seed.</summary>
    int Seed { get; }
}
