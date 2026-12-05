using TMConcept.Providers.OAuth;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// Makes the "Connect with …" panel of one key sign-in (plan 0.1.97 review: Settings → API keys builds one panel for every registered
/// <see cref="IKeySignIn"/>, so another provider's sign-in only adds its class and its registration).
/// </summary>
public interface IKeySignInViewModelFactory
{
    /// <summary>A new panel over <paramref name="signIn"/>.</summary>
    IKeySignInViewModel Create(IKeySignIn signIn);
}
