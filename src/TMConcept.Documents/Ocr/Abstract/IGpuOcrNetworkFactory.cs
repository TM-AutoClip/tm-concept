namespace TMConcept.Documents.Ocr;

/// <summary>
/// The graphics card's <see cref="IOcrNetworkFactory"/> (DirectML, Windows): the role the local OCR takes for its card, so it is given the
/// card's factory by contract and not by class (group audit "kod düzeni", 0.1.95).
/// </summary>
public interface IGpuOcrNetworkFactory : IOcrNetworkFactory
{
}
