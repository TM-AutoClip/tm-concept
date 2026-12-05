using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Startup;
using TMConcept.Providers.OAuth;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IKeySignInViewModelFactory" />
public sealed class KeySignInViewModelFactory(IKeySavedFollowUp keySaved, IConfirmDialog confirm, IShellLauncher shell, IWindowHost host, IAppText text,
    ILogger<KeySignInViewModel> logger) : IKeySignInViewModelFactory
{
    /// <inheritdoc />
    public IKeySignInViewModel Create(IKeySignIn signIn)
    {
        ArgumentNullException.ThrowIfNull(signIn);
        return new KeySignInViewModel(signIn, keySaved, confirm, shell, host, text, logger);
    }
}
