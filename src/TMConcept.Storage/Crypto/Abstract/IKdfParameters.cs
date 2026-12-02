namespace TMConcept.Storage.Crypto;

/// <summary>The cost of Argon2id for one derived key: memory, passes and lanes.</summary>
public interface IKdfParameters
{
    /// <summary>Memory in KiB.</summary>
    int MemoryKiB { get; }

    /// <summary>Passes.</summary>
    int Iterations { get; }

    /// <summary>Lanes.</summary>
    int Parallelism { get; }
}
