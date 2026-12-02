namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="ListedModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IListedModel
{
    /// <summary>See <see cref="ListedModel.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="ListedModel.ContextTokens"/>.</summary>
    long ContextTokens { get; }

    /// <summary>See <see cref="ListedModel.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ListedModel.Vision"/>.</summary>
    bool Vision { get; }

    /// <summary>See <see cref="ListedModel.CanThink"/>.</summary>
    bool CanThink { get; }

    /// <summary>See <see cref="ListedModel.JsonSchema"/>.</summary>
    bool JsonSchema { get; }

    /// <summary>See <see cref="ListedModel.SizeBytes"/>.</summary>
    long SizeBytes { get; }
}
