using Avalonia.Input.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Providers;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Startup;
using TMConcept.Providers.OAuth;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// <see cref="IKeySignInViewModel"/> over the app's key sign-in (<see cref="IKeySignIn"/>; plan 0.1.97: OpenRouter). The key it gets is saved
/// as the row "&lt;provider&gt; (connection)" and the provider's lists are read in the background like after a pasted key
/// (<see cref="IKeySavedFollowUp"/>: OpenRouter's free models). Texts by the sign-in's codes; nothing secret is shown or logged.
/// </summary>
public sealed partial class KeySignInViewModel(IKeySignIn signIn, IKeySavedFollowUp keySaved, IConfirmDialog confirm, IShellLauncher shell,
    IWindowHost host, IAppText text, ILogger<KeySignInViewModel> logger) : ViewModelBase, IKeySignInViewModel, IKeySignInBrowser
{
    private CancellationTokenSource? _running;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public string Provider => signIn.Provider;

    /// <inheritdoc />
    public string Note => text["keysignin.note." + signIn.Provider];

    /// <inheritdoc />
    public string ConnectText => text.Format("keysignin.connect", signIn.Name);

    /// <inheritdoc />
    [ObservableProperty]
    public partial string State { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool Connected { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAddress))]
    public partial bool Busy { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAddress))]
    public partial string Address { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool HasAddress => Busy && Address.Length > 0;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string PastedCode { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool Failed { get; set; }

    /// <inheritdoc />
    public async Task ReloadAsync()
    {
        OnPropertyChanged(nameof(Note));
        OnPropertyChanged(nameof(ConnectText));
        try
        {
            var key = await signIn.ConnectionAsync(CancellationToken.None).ConfigureAwait(true);
            Connected = key is not null;
            State = key is null
                ? text.Format("keysignin.state.out", signIn.Name)
                : "✓ " + text.Format("keysignin.state.in", signIn.Name, key.CreatedAtUtc.ToLocalTime().ToString("g", text.Culture));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The {Provider} connection could not be read", signIn.Name);
            State = text.Format("error.generic", ex.Message);
        }
    }

    /// <summary>Connects: the browser opens, the window stays free; Cancel ends the wait.</summary>
    [RelayCommand]
    public async Task ConnectAsync()
    {
        if (Busy)
        {
            return;
        }

        using var running = new CancellationTokenSource();
        _running = running;
        Busy = true;
        Failed = false;
        PastedCode = string.Empty;
        Status = text.Format("keysignin.waiting", signIn.Name);
        var connected = false;
        try
        {
            await signIn.SignInAsync(text.Format("keysignin.row_label", signIn.Name),
                new LoopbackPages(text.Format("keysignin.page.done", signIn.Name), text["keysignin.page.failed"]), this, running.Token).ConfigureAwait(true);
            connected = true;
            Status = "✓ " + text.Format("keysignin.connected", signIn.Name);
        }
        catch (OperationCanceledException)
        {
            Status = text["keysignin.canceled"];
            logger.LogInformation("{Provider} connection canceled", signIn.Name);
        }
        catch (KeySignInException ex)
        {
            Failed = true;
            // A code with a text of its own (keysignin.fail.<code>) is said as it is; any other reads as the generic one.
            Status = "✗ " + text[text.Has("keysignin.fail." + ex.Code) ? "keysignin.fail." + ex.Code : "keysignin.fail.other"];
            logger.LogWarning("{Provider} connection failed ({Code})", signIn.Name, ex.Code);
        }
        catch (ProviderException ex)
        {
            Failed = true;
            Status = "✗ " + text.Format("keysignin.fail.exchange", ProviderErrors.Text(text, ex.Code));
            logger.LogWarning("{Provider} connection: the code could not be exchanged ({Code})", signIn.Name, ex.Code);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The local listener could not start (SocketException) or the key could not be saved: said here, the app goes on.
            Failed = true;
            Status = "✗ " + text.Format("error.generic", ex.Message);
            logger.LogError(ex, "{Provider} connection failed", signIn.Name);
        }
        finally
        {
            _running = null;
            Busy = false;
            Address = string.Empty;
            PastedCode = string.Empty;
        }

        if (connected)
        {
            _ = keySaved.Saved(signIn.Provider);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>Ends the wait for the browser.</summary>
    [RelayCommand]
    public void Cancel() => _running?.Cancel();

    /// <summary>Hands the pasted code to the waiting sign-in (said when it could not be used).</summary>
    [RelayCommand]
    public void Paste()
    {
        if (!signIn.Paste(PastedCode))
        {
            Failed = true;
            Status = "✗ " + text["keysignin.paste.refused"];
        }
    }

    /// <summary>Copies the sign-in address.</summary>
    [RelayCommand]
    public async Task CopyAddressAsync()
    {
        if (Address.Length > 0 && host.Active?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(Address).ConfigureAwait(true);
            logger.LogInformation("{Provider} connection: the address was copied", signIn.Name);
        }
    }

    /// <summary>Deletes the connection's key row for good after a confirmation; the key is revoked on the provider's page.</summary>
    [RelayCommand]
    public async Task DisconnectAsync()
    {
        var answer = await confirm.AskAsync(text["keysignin.disconnect.title"], text.Format("keysignin.disconnect.message", signIn.Name),
            text["keysignin.disconnect"], danger: true).ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return;
        }

        try
        {
            await signIn.DisconnectAsync(CancellationToken.None).ConfigureAwait(true);
            Failed = false;
            Status = text.Format("keysignin.disconnected", signIn.Name);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The {Provider} connection could not be deleted", signIn.Name);
            Failed = true;
            Status = text.Format("error.generic", ex.Message);
        }

        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>Opens the provider's key page (the key is revoked there).</summary>
    [RelayCommand]
    public void OpenRevokePage() => Open(signIn.RevokePage);

    /// <inheritdoc />
    void IKeySignInBrowser.Show(Uri address) => Address = address.AbsoluteUri;

    /// <inheritdoc />
    bool IKeySignInBrowser.Open(Uri address)
    {
        if (Open(address))
        {
            return true;
        }

        Status = text.Format("keysignin.no_browser", signIn.Name);
        return false;
    }

    private bool Open(Uri address)
    {
        try
        {
            shell.Open(address);
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            logger.LogWarning("{Provider} connection: a page could not be opened in the browser ({Kind})", signIn.Name, ex.GetType().Name);
            return false;
        }
    }
}
