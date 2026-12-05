using TMConcept.Storage.Backup;

namespace TMConcept.Storage.Stores;

/// <summary>
/// The keys of the settings table (one row per JSON document) and which backup part each belongs to (S4 of the code layout report, B15). A
/// store that adds a key adds it here; a key that works as a secret is <see cref="BackupParts.Keys"/> and leaves a backup without the keys.
/// </summary>
public static class SettingKeys
{
    /// <summary>The app's settings document (<see cref="SettingsStore"/>).</summary>
    public const string App = "app";

    /// <summary>The saved palettes (<see cref="VideoPaletteStore"/>).</summary>
    public const string VideoPalettes = "video-palettes";

    /// <summary>The local servers without their tokens (<see cref="EndpointStore"/>).</summary>
    public const string Endpoints = "endpoints";

    /// <summary>The local servers' tokens (a secret: only in a backup with the keys).</summary>
    public const string EndpointTokens = "endpoint-tokens";

    /// <summary>Start of the sign-ins, one row per provider (a secret: only in a backup with the keys; <see cref="SignInStore"/>).</summary>
    public const string SignInPrefix = "sign-in.";

    /// <summary>Start of the voice lists read from an account, one row per provider (<see cref="AccountVoiceCache"/>).</summary>
    public const string AccountVoicesPrefix = "voices.";

    /// <summary>Start of the model lists read with a key, one row per provider (plan 0.1.96, <see cref="AccountModelCache"/>).</summary>
    public const string AccountModelsPrefix = "account-models.";

    /// <summary>The backup key kept in the database (never in a backup).</summary>
    public const string BackupKey = "backup-key";

    /// <summary>When the last daily backup was written (never in a backup).</summary>
    public const string BackupLast = "backup-last";

    /// <summary>When the last other backup was written (never in a backup).</summary>
    public const string BackupLastManual = "backup-last-manual";

    /// <summary>What the automatic backups hold (with the settings).</summary>
    public const string BackupContents = "backup-contents";

    /// <summary>The Müzik üret page's last prompt form (music 2, <see cref="MusicFormStore"/>).</summary>
    public const string MusicPageForm = "music-page-form";

    /// <summary>Every key with its backup part (catalog data).</summary>
    internal static IReadOnlyList<SettingKey> All { get; } =
    [
        new(App, false, BackupParts.Settings),
        new(VideoPalettes, false, BackupParts.Settings),
        new(Endpoints, false, BackupParts.Settings),
        new(EndpointTokens, false, BackupParts.Keys),
        new(SignInPrefix, true, BackupParts.Keys),
        new(AccountVoicesPrefix, true, BackupParts.Settings),
        new(AccountModelsPrefix, true, BackupParts.Settings),
        new(BackupKey, false, BackupParts.Never),
        new(BackupLast, false, BackupParts.Never),
        new(BackupLastManual, false, BackupParts.Never),
        new(BackupContents, false, BackupParts.Settings),
        new(MusicPageForm, false, BackupParts.Settings),
    ];
}
