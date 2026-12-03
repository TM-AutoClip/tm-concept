using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>The music model list of the tests (music 1): one model, listed, ready and resolved with a fake key, made by one fake generator.</summary>
internal sealed class FakeListedGenerator(FakeLengthGenerator generator, CatalogModel entry) : IMusicGenerators
{
    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> Models => [entry];

    /// <inheritdoc />
    public CatalogModel? Find(string key) => key == ModelBase.KeyOf(entry) ? entry : null;

    /// <inheritdoc />
    public bool Ready(CatalogModel model) => generator.Ready(model);

    /// <inheritdoc />
    public Task<ResolvedModel> ResolveAsync(CatalogModel model, CancellationToken cancellationToken) =>
        Task.FromResult(new ResolvedModel(model, new ApiKey { Provider = model.Provider, Secret = "key" }, string.Empty));

    /// <inheritdoc />
    public IAudioGenerator? For(CatalogModel model) => generator.Handles(model, AudioKind.Music) ? generator : null;
}
