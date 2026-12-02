namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="LoadedServerModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ILoadedServerModel
{
    /// <summary>See <see cref="LoadedServerModel.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="LoadedServerModel.TotalBytes"/>.</summary>
    long TotalBytes { get; }

    /// <summary>See <see cref="LoadedServerModel.VideoMemoryBytes"/>.</summary>
    long VideoMemoryBytes { get; }

    /// <summary>See <see cref="LoadedServerModel.ContextTokens"/>.</summary>
    long ContextTokens { get; }

    /// <summary>The part in main memory (what did not fit on the card: slower).</summary>
    long MainMemoryBytes { get; }

    /// <summary>Whether the server reported the memory figures.</summary>
    bool HasMemory { get; }
}
