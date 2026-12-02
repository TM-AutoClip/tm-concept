namespace TMConcept.Storage.Keys;

/// <summary>The database key's vault: creates, opens, re-seals, installs and locks the database key.</summary>
public interface IVault
{
    /// <summary>Current state.</summary>
    VaultState State { get; }

    /// <summary>The automatic protector of this computer, or <c>null</c> when none works.</summary>
    IKeyProtector? AutomaticProtector { get; }

    /// <summary>The master password protector.</summary>
    IKeyProtector PasswordProtector { get; }

    /// <summary>Method used by the current key file (<c>null</c> before creation).</summary>
    string? Method { get; }

    /// <summary>First start: a new key sealed with the protector, and an empty database.</summary>
    Task CreateAsync(IKeyProtector protector, CancellationToken cancellationToken);

    /// <summary>Opens the key and brings the database to this version's schema.</summary>
    Task OpenAsync(CancellationToken cancellationToken);

    /// <summary>Opens the key, telling the caller once the key is open.</summary>
    Task OpenAsync(Action? keyOpened, CancellationToken cancellationToken);

    /// <summary>Seals the key again with another protector.</summary>
    Task ChangeProtectionAsync(IKeyProtector protector, CancellationToken cancellationToken);

    /// <summary>Puts a restored database file and its key in place.</summary>
    Task InstallAsync(string databaseFile, byte[] dek, IKeyProtector protector, CancellationToken cancellationToken);

    /// <summary>Forgets the key.</summary>
    void Lock();

    /// <summary>Moves the database and key file aside; returns where.</summary>
    string SetAside();
}
