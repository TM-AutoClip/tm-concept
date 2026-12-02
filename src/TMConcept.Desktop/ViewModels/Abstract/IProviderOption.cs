using TMConcept.Core.Providers;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ProviderOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IProviderOption
{
    /// <summary>See <see cref="ProviderOption.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="ProviderOption.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ProviderOption.Provider"/>.</summary>
    IProvider? Provider { get; }

    /// <summary>See <see cref="ProviderOption.IsEndpoint"/>.</summary>
    bool IsEndpoint { get; }
}
