namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="SceneText"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface ISceneText
{
    /// <summary>See <see cref="SceneText.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="SceneText.Header"/>.</summary>
    string Header { get; }

    /// <summary>See <see cref="SceneText.Visual"/>.</summary>
    string Visual { get; }

    /// <summary>See <see cref="SceneText.Narration"/>.</summary>
    string Narration { get; }

    /// <summary>See <see cref="SceneText.HasVisual"/>.</summary>
    bool HasVisual { get; }
}
