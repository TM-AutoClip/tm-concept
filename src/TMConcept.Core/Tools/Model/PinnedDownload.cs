namespace TMConcept.Core.Tools;

/// <summary>
/// One pinned download of a store (28 Nov 2026 for the local music models; every pinned file store since S8 of 29 Nov 2026,
/// <see cref="PinnedAssetStoreBase{TKey}"/>): the file (its address, SHA-256 and size) and where it goes.
/// </summary>
/// <param name="File">The file (<see cref="ToolArchive.ExecutablePath"/> names it in a log or progress line).</param>
/// <param name="Target">Its full path on this computer.</param>
public sealed record PinnedDownload(ToolArchive File, string Target) : IPinnedDownload;
