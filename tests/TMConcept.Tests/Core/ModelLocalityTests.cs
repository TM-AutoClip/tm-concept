using Shouldly;
using TMConcept.Core.Documents;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Tests.Core;

/// <summary>
/// S1 (28 Nov 2026): one definition of "runs on this computer or a server of the user". The time estimate counted a local server's models
/// (provider <c>endpoint:&lt;guid&gt;</c>) as online, because it compared the provider with the bare "endpoint".
/// </summary>
public sealed class ModelLocalityTests
{
    [Fact]
    public void ALocalServersModelRunsHereInTheTimeEstimateToo()
    {
        var server = new CatalogModel { Provider = EndpointCodes.For(Guid.NewGuid()), Id = "qwen3:8b", Name = "qwen3:8b" };

        ModelLocality.RunsHere(server).ShouldBeTrue();
        ModelSpeed.For(server, 0).Local.ShouldBeTrue("the user's own Ollama / LM Studio is not an online model");
        ModelSpeed.For(server, 0).LatencySeconds.ShouldBe(2);
        StepModelResolver.NeedsKey(server.Provider).ShouldBeFalse();
    }

    [Theory]
    [InlineData(ModelProviders.Local, true)]
    [InlineData(ModelProviders.AppOllama, true)]
    [InlineData("anthropic", false)]
    [InlineData(ModelProviders.Endpoint, false)]
    [InlineData(null, false)]
    public void OnlyTheAppsOwnModelsItsOllamaAndLocalServersRunHere(string? provider, bool here) => ModelLocality.RunsHere(provider).ShouldBe(here);
}
