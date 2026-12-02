using Shouldly;
using TMConcept.Core.Endpoints;
using TMConcept.Documents.Web;
using TMConcept.Providers.Endpoints;

namespace TMConcept.Tests.Providers;

/// <summary>
/// 0.1.83: the kind of a local server is one class each (<see cref="ILocalServerKind"/>) instead of if/else and switch on
/// <see cref="EndpointKind"/>; the addresses they give are the ones the branch gave.
/// </summary>
public sealed class LocalServerKindTests
{
    [Fact]
    public void EveryKindHasExactlyOneClass() =>
        ServerKinds.All.Select(k => k.Kind).ShouldBe(Enum.GetValues<EndpointKind>(), ignoreOrder: true);

    /// <summary>
    /// 0.1.83 review: the app's own container, not the test list, has one class for every kind (a kind added later without its line in
    /// ProviderServices would otherwise fail every chat on such a server at run time; ValidateOnBuild cannot see a missing list entry).
    /// </summary>
    [Fact]
    public void TheContainerRegistersOneClassForEveryKind()
    {
        using var harness = new TMConcept.Tests.Desktop.DesktopHarness();
        harness.Get<IEnumerable<ILocalServerKind>>().Select(k => k.Kind).ShouldBe(Enum.GetValues<EndpointKind>(), ignoreOrder: true);
    }

    [Fact]
    public async Task AKindWithNoClassIsNamedInTheError()
    {
        using var harness = new TMConcept.Tests.Desktop.DesktopHarness();
        using var transport = new EndpointChatTransport(harness.Get<IEndpointRegistry>(), harness.Get<EndpointTransport>(), [new GenericServerKind()],
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
        var ex = await Should.ThrowAsync<InvalidOperationException>(() =>
            transport.LoadedAsync(new LocalEndpoint { BaseUrl = "http://127.0.0.1:11434/v1", Kind = EndpointKind.Ollama, Name = "x" }, CancellationToken.None));
        ex.Message.ShouldContain(nameof(EndpointKind.Ollama));
    }

    [Theory]
    [InlineData(EndpointKind.Generic, "http://127.0.0.1:8080/v1", "http://127.0.0.1:8080/v1/")]
    [InlineData(EndpointKind.LmStudio, "http://127.0.0.1:1234", "http://127.0.0.1:1234/v1/")]
    [InlineData(EndpointKind.LmStudio, "http://127.0.0.1:1234/api/v1", "http://127.0.0.1:1234/v1/")]
    [InlineData(EndpointKind.Ollama, "http://127.0.0.1:11434/v1", "http://127.0.0.1:11434/v1/")]
    public void TheChatBaseIsTheOneTheKindBranchGave(EndpointKind kind, string saved, string expected)
    {
        var endpoint = new LocalEndpoint { BaseUrl = saved, Kind = kind };
        ServerKinds.Of(kind).ChatBase(endpoint).AbsoluteUri.ShouldBe(new Uri(expected).AbsoluteUri);
    }

    [Fact]
    public void AnInvalidSavedAddressIsRefusedByEveryKind()
    {
        foreach (var kind in ServerKinds.All)
        {
            Should.Throw<InvalidOperationException>(() => kind.ChatBase(new LocalEndpoint { BaseUrl = "not an address", Kind = kind.Kind }));
        }
    }

    [Fact]
    public async Task AGenericServerHasNoLoadedList()
    {
        var loaded = await ServerKinds.Of(EndpointKind.Generic).LoadedAsync(null!, new LocalEndpoint { BaseUrl = "http://127.0.0.1:8080/v1" }, CancellationToken.None);
        loaded.ShouldBeEmpty();
    }

    [Fact]
    public void TheDocumentTransportCarriesItsAddressRule()
    {
        var policy = new PublicNetworkPolicy();
        TMConcept.Documents.Web.DocumentTransport.Network(policy).Addresses.ShouldBeSameAs(policy);
        new TMConcept.Documents.Web.DocumentTransport(() => new HttpClientHandler()).Addresses.ShouldBeOfType<PublicNetworkPolicy>();
        policy.IsLocalHost("intranet").ShouldBeTrue();
        policy.IsLocalHost("10.0.0.1").ShouldBeTrue();
        policy.IsLocalHost("example.com").ShouldBeFalse();
    }
}
