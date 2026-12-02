using TMConcept.Core.Documents;

namespace TMConcept.Desktop.Documents;

/// <summary>One add (or read of missing pages) of the document library: for a profile, with its progress, stoppable.</summary>
public delegate Task<DocumentAddResult> DocumentAdd(Guid profile, IProgress<DocumentProgress> progress, CancellationToken cancellationToken);
