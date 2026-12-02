namespace TMConcept.Storage.Crypto;

/// <summary>A key derived from a password: its salt, the cost it was derived with and the key bytes.</summary>
public interface IDerivedKey
{
    /// <summary>The salt.</summary>
    byte[] Salt { get; }

    /// <summary>The Argon2id cost.</summary>
    KdfParameters Kdf { get; }

    /// <summary>The 256-bit key.</summary>
    byte[] Key { get; }
}
