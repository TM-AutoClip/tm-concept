namespace TMConcept.Desktop.Work;

/// <summary>What <see cref="WorkStatus"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IWorkStatus
{
    /// <summary>The shown step changed.</summary>
    event EventHandler? Changed;

    /// <summary>The newest step; empty when nothing runs.</summary>
    string Text { get; }

    /// <summary>Whether a work shows a step.</summary>
    bool Active { get; }

    /// <summary>Shows (or replaces) <paramref name="owner"/>'s step.</summary>
    void Show(object owner, string text);

    /// <summary>Removes <paramref name="owner"/>'s step (its work ended).</summary>
    void Clear(object owner);
}
