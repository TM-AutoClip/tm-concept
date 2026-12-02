namespace TMConcept.Desktop.Os;

/// <summary>The contract of <see cref="StartupMessage"/>: a message for a start that cannot go on before any window exists.</summary>
public interface IStartupMessage
{
    /// <summary>Shows <paramref name="text"/> and waits until it is closed.</summary>
    void Show(string title, string text);
}
