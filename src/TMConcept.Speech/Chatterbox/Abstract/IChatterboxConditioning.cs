namespace TMConcept.Speech.Chatterbox;

/// <summary>What the speech encoder gave for one voice sample (kept while the same sample is used).</summary>
internal interface IChatterboxConditioning
{
    /// <summary>The sample's hash.</summary>
    string Key { get; }

    /// <summary>The number of feature tokens.</summary>
    int FeatureTokens { get; }
}
