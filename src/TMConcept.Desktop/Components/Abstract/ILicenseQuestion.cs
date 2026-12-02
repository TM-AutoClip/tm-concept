namespace TMConcept.Desktop.Components;

/// <summary>The read side of <see cref="LicenseQuestion"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface ILicenseQuestion
{
    /// <summary>See <see cref="LicenseQuestion.Key"/>.</summary>
    string Key { get; }

    /// <summary>See <see cref="LicenseQuestion.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="LicenseQuestion.Message"/>.</summary>
    string Message { get; }

    /// <summary>See <see cref="LicenseQuestion.LogName"/>.</summary>
    string LogName { get; }
}
