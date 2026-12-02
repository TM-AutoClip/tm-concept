using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>
/// One kind of model the speech worker can hold: the embedding model, Chatterbox, Ahenk Cep or a sherpa-onnx voice (0.1.84 code layout: one
/// sealed class per kind, registered in the worker process's own container, instead of an if/else chain in the worker). The worker asks the
/// models in their <see cref="Order"/> and loads the first whose files are in its folder; the sherpa-onnx voice comes last and takes any
/// folder.
/// </summary>
public interface IWorkerModel
{
    /// <summary>Where the model stands when the worker looks for the one in its folder (lowest first).</summary>
    int Order { get; }

    /// <summary>Whether the worker's folder (the current folder) holds this model.</summary>
    bool IsHere();

    /// <summary>Loads the model with the libraries of <paramref name="libraryFolder"/> and <paramref name="threads"/> processor threads.</summary>
    IWorkerSession Load(string libraryFolder, int threads, ILogger logger);
}
