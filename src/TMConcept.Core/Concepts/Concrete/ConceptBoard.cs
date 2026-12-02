using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Concepts;

/// <summary>The app's one <see cref="IConceptBoard"/> (0.1.82, slowness 2).</summary>
public sealed class ConceptBoard(IConceptStore store, IConceptWriteNotice notice, TimeProvider clock, ILogger<ConceptBoard> logger)
    : ConceptBoardBase(store, notice, clock, logger);
