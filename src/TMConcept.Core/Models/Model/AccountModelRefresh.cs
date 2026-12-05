namespace TMConcept.Core.Models;

/// <summary>
/// The outcome of reading a provider's model list: <see cref="Ok"/> with the number of ids read, or the reason it was not read
/// (<see cref="Code"/>: "provider" = the provider lists no models, "key" = no key saved, else the provider's failure code).
/// <see cref="Kept"/>: a list of the key is offered after it (the one read, or on a failure the last one read before); false = only the
/// built-in models of the provider are offered.
/// </summary>
public sealed record AccountModelRefresh(bool Ok, int Count, string Code, bool Kept) : IAccountModelRefresh;
