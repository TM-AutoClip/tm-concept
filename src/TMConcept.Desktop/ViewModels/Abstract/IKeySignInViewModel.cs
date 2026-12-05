using CommunityToolkit.Mvvm.Input;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// "Connect with …" of one key sign-in on Settings → API keys (plan 0.1.97: OpenRouter): the connection's state, the button that opens the browser and waits
/// (Cancel stops it), the address to copy and a box to paste the code when the browser cannot reach the app, and "Disconnect" (the key row
/// is deleted here; the provider's key page is offered to revoke it there). The API key form stays beside it as the other way in.
/// </summary>
public interface IKeySignInViewModel : IViewModel
{
    /// <summary>Raised when the connection's key row was written or deleted (the key list reads again).</summary>
    event EventHandler? Changed;

    /// <summary>The provider code the panel is for.</summary>
    string Provider { get; }

    /// <summary>The button's text: "Connect with &lt;provider&gt;".</summary>
    string ConnectText { get; }

    /// <summary>The connection's state line.</summary>
    string State { get; }

    /// <summary>Connected now.</summary>
    bool Connected { get; }

    /// <summary>Waiting for the browser.</summary>
    bool Busy { get; }

    /// <summary>The sign-in address while waiting (to copy).</summary>
    string Address { get; }

    /// <summary>Whether the address and the paste box are shown.</summary>
    bool HasAddress { get; }

    /// <summary>The code (or the whole address the browser ended on) the user pastes.</summary>
    string PastedCode { get; set; }

    /// <summary>The outcome of the last action.</summary>
    string Status { get; }

    /// <summary>Whether <see cref="Status"/> is an error.</summary>
    bool Failed { get; }

    /// <summary>The provider's one line about the setting its free models need (the account's training permission).</summary>
    string Note { get; }

    /// <summary>Connects (the browser opens; the window stays free).</summary>
    IAsyncRelayCommand ConnectCommand { get; }

    /// <summary>Stops the wait for the browser.</summary>
    IRelayCommand CancelCommand { get; }

    /// <summary>Hands the pasted code to the waiting sign-in.</summary>
    IRelayCommand PasteCommand { get; }

    /// <summary>Copies the sign-in address.</summary>
    IAsyncRelayCommand CopyAddressCommand { get; }

    /// <summary>Deletes the connection's key row after a confirmation and points to the provider's page to revoke the key.</summary>
    IAsyncRelayCommand DisconnectCommand { get; }

    /// <summary>Opens the provider's key page (to revoke the key there).</summary>
    IRelayCommand OpenRevokePageCommand { get; }

    /// <summary>Reads the connection's state.</summary>
    Task ReloadAsync();
}
