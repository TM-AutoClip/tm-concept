namespace TMConcept.Core.Components;

/// <summary>The contract of <see cref="ComponentFolders"/>: whether a component's folder holds an install.</summary>
public interface IComponentFolders
{
    /// <summary>Whether <paramref name="folder"/> exists and holds at least one finished file (in any sub folder).</summary>
    bool HasContent(string folder);
}
