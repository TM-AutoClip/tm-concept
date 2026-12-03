using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>The music models of one generator of the tests (music 1): its model is ready and resolved with a fake key.</summary>
internal sealed class FakeOneGenerator(FakeLengthGenerator generator) : IMusicGenerators
{
    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> Models => [];

    /// <inheritdoc />
    public CatalogModel? Find(string key) => null;

    /// <inheritdoc />
    public bool Ready(CatalogModel model) => generator.Ready(model);

    /// <inheritdoc />
    public Task<ResolvedModel> ResolveAsync(CatalogModel model, CancellationToken cancellationToken) =>
        Task.FromResult(new ResolvedModel(model, new ApiKey { Provider = model.Provider, Secret = "key" }, string.Empty));

    /// <inheritdoc />
    public IAudioGenerator? For(CatalogModel model) => generator.Handles(model, AudioKind.Music) ? generator : null;
}
