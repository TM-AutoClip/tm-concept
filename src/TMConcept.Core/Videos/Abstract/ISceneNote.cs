namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="SceneNote"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISceneNote
{
    /// <summary>See <see cref="SceneNote.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="SceneNote.Text"/>.</summary>
    string Text { get; }
}
