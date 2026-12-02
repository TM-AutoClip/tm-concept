namespace TMConcept.Core.Speech;

/// <summary>A voice of an engine.</summary>
public sealed record SpeechVoice(string Id, string Label) : ISpeechVoice;
