using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Tests;

/// <summary>The model directory of <c>sources</c> with an empty list of saved servers (tests that do not change the servers).</summary>
internal static class TestModelDirectory
{
    public static ModelDirectory Of(IEnumerable<ILocalModelSource> sources) =>
        new(sources, new EndpointRegistry(new Providers.MemoryEndpointStore(), NullLogger<EndpointRegistry>.Instance));
}
