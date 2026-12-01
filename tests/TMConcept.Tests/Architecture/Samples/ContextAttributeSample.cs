using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A hand-written class given EF's [DbContext] attribute: not tool-made, since it does not derive from what EF generates it with.</summary>
[DbContext(typeof(DbContext))]
public sealed class ContextAttributeSample
{
}
