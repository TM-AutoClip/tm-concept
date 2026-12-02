namespace TMConcept.Desktop.Paths;

/// <summary>
/// The interface preferences of this computer (<c>preferences.json</c> next to the data: language, graphics card, log panel, image
/// acceleration…; code layout 4, 0.1.87: readers took the concrete file class before). They are read before unlock, so they are not in the
/// encrypted database.
/// </summary>
public interface IUiPreferences
{
    /// <summary>The preferences (defaults when the file is missing or unreadable; the reason is logged).</summary>
    UiPreferences Read();

    /// <summary>Changes the stored preferences (read, change, write), so one preference never resets another.</summary>
    void Change(Action<UiPreferences> change);

    /// <summary>Writes the preferences.</summary>
    void Write(UiPreferences preferences);
}
