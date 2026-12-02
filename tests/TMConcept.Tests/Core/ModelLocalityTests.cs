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

        server.RunsHere.ShouldBeTrue();
        server.Origin.ShouldBe(ModelOrigin.Endpoint);
        ModelSpeed.For(server, 0).Provider.RunsHere.ShouldBeTrue("the user's own Ollama / LM Studio is not an online model");
        ModelSpeed.For(server, 0).LatencySeconds.ShouldBe(2);
        StepModelResolver.NeedsKey(server.Provider).ShouldBeFalse();
    }

    [Theory]
    [InlineData(ModelProviders.Local, ModelOrigin.Local, true)]
    [InlineData(ModelProviders.AppOllama, ModelOrigin.AppOllama, true)]
    [InlineData("anthropic", ModelOrigin.Online, false)]
    [InlineData(ModelProviders.Endpoint, ModelOrigin.Online, false)]
    [InlineData(ModelProviders.Off, ModelOrigin.Off, false)]
    [InlineData(null, ModelOrigin.Online, false)]
    public void OnlyTheAppsOwnModelsItsOllamaAndLocalServersRunHere(string? provider, ModelOrigin origin, bool here)
    {
        // S3 (B10): the provider text is read once as an origin; every decision uses the origin.
        new ProviderCode(provider).Origin.ShouldBe(origin);
        new ProviderCode(provider).RunsHere.ShouldBe(here);
    }

    [Fact]
    public void TheOriginIsNeverWrittenIntoACatalogFile()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new CatalogModel { Provider = ModelProviders.Local, Id = "kokoro" });
        json.ShouldNotContain("Origin");
        json.ShouldNotContain("RunsHere");
        json.ShouldNotContain("IsLocalOcr");
        json.ShouldNotContain("NeedsCard");
    }
}
