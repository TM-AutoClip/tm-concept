namespace TMConcept.Core.Notifications;

/// <summary>The read side of <see cref="AppNotification"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppNotification
{
    /// <summary>See <see cref="AppNotification.Kind"/>.</summary>
    NotificationKind Kind { get; }

    /// <summary>See <see cref="AppNotification.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="AppNotification.Message"/>.</summary>
    string Message { get; }
}
