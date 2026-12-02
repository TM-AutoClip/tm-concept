namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="AssetEntry"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IAssetEntry
{
    /// <summary>What it is (<see cref="AssetKinds"/>).</summary>
    string Kind { get; }

    /// <summary>Its name (the track's title, or the file's name without its folder).</summary>
    string Name { get; }

    /// <summary>Who made it (empty when not known).</summary>
    string Artist { get; }

    /// <summary>Where it came from (a web address; empty for the user's own file).</summary>
    string SourceUrl { get; }

    /// <summary>Its licence ("CC BY 4.0", <see cref="AssetLicenses.OwnFile"/>…).</summary>
    string License { get; }

    /// <summary>The credit it asks for, ready to paste into the video's description (empty = none asked).</summary>
    string Attribution { get; }

    /// <summary>The file's name in the version folder (inside <see cref="VideoFolders.Music"/> for music).</summary>
    string File { get; }
}
