namespace TMConcept.Storage.Keys;

/// <summary>The database key while the vault is open: held in memory only, cleared when it locks.</summary>
public interface IDatabaseKey
{
    /// <summary>Whether a key is loaded.</summary>
    bool IsLoaded { get; }

    /// <summary>Loads a 32-byte key (a copy of it).</summary>
    void Load(byte[] key);

    /// <summary>A copy of the key.</summary>
    byte[] Copy();

    /// <summary>The key as the database passphrase (hex).</summary>
    string Passphrase();

    /// <summary>Overwrites the key with zeros and forgets it.</summary>
    void Clear();
}
