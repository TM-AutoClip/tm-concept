namespace TMConcept.Core.Models;

/// <summary>The writer side of <see cref="IModelRetirement"/>: the repository's model catalog gives its list of retired models at start.</summary>
public interface IRetiredModelList : IModelRetirement
{
    /// <summary>Replaces the listed retired models (keys "provider/id", <see cref="ModelBase.KeyOf"/>).</summary>
    void Replace(IReadOnlyCollection<string> modelKeys);
}
