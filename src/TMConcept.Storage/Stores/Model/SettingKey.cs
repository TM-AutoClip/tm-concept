using Microsoft.EntityFrameworkCore;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// A key (or key prefix) of the settings table with the backup part its rows belong to (S4 of the code layout report, B15): whether a row is a
/// secret was known only by the backup's clean-up, by hand, before. Listed once in <see cref="SettingKeys"/>.
/// </summary>
/// <param name="Name">The key, or the start of the keys when <paramref name="Prefix"/>.</param>
/// <param name="Prefix">One row per item (<c>sign-in.&lt;provider&gt;</c>): every key that starts with <paramref name="Name"/>.</param>
/// <param name="Part">The backup part its rows belong to.</param>
internal sealed record SettingKey(string Name, bool Prefix, BackupPart Part) : ISettingKey
{
    /// <summary>The rows of this key in <paramref name="db"/>.</summary>
    public IQueryable<SettingRow> Rows(ConceptDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        var name = Name;
        return Prefix ? db.Settings.Where(s => EF.Functions.Like(s.Key, name + "%")) : db.Settings.Where(s => s.Key == name);
    }
}
