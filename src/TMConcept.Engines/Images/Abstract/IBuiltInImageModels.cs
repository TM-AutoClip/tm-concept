namespace TMConcept.Engines.Images;

/// <summary>The local image models that come with the app (always offered, never replaced by the repository's catalog).</summary>
public interface IBuiltInImageModels
{
    /// <summary>Every built-in model, by memory class.</summary>
    IReadOnlyList<LocalImageModel> Models { get; }
}
